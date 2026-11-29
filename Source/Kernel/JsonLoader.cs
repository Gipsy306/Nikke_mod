using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Nikke
{
    /// <summary>
    /// Reads the mod's JSON content from embedded resources.
    ///
    /// Why embedded and not files on disk:
    ///   * zero file IO at runtime -> no "Files" capability, no trust prompt;
    ///   * impossible to break the mod by deleting a data file;
    ///   * one DLL is the whole mod (Workshop friendly).
    ///
    /// Cost: a rebuild after editing Content/*.json. Tools/build.ps1 does
    /// build + deploy in one step, so the authoring loop stays short.
    ///
    /// Layout:  Content/&lt;folder&gt;/&lt;file&gt;.json   (nested folders allowed)
    /// Each file is a JSON array of objects; a single object is also accepted.
    ///
    /// Two authoring conveniences that matter for a large content pack:
    ///   * a field declared as List&lt;string&gt; accepts either an array or one
    ///     string, so `"if": "flag:x"` and `"if": ["flag:x"]` both work;
    ///   * array entries are parsed ONE BY ONE, so a single malformed entry is
    ///     reported with its index and the rest of the file still loads.
    /// </summary>
    internal static class JsonLoader
    {
        internal sealed class File<T>
        {
            public string Path;      // "items/core.json"
            public List<T> Items;    // never null
        }

        private static readonly System.Reflection.Assembly Assembly = typeof(JsonLoader).Assembly;

        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            // Missing members keep their C# defaults; unknown members are ignored,
            // so old content keeps loading after a schema addition.
            MissingMemberHandling = MissingMemberHandling.Ignore,
            NullValueHandling = NullValueHandling.Ignore,
            Converters = { new StringListConverter() },
        };

        /// <summary>All JSON files under Content/&lt;folder&gt;, sorted by path.</summary>
        public static List<File<T>> LoadFolder<T>(string folder)
        {
            var result = new List<File<T>>();

            // ToRelative() already strips the assembly prefix, so a resource named
            // "Nikke.Content.items.core.json" becomes "items/core.json". The
            // folder prefix must therefore NOT include "Content/".
            string prefix = folder.Trim('/') + "/";

            foreach (string resource in Assembly.GetManifestResourceNames())
            {
                string relative = ToRelative(resource);
                if (relative == null) continue;
                if (!relative.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                if (!relative.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) continue;

                string json = ReadResource(resource);
                if (json == null) continue;

                var file = new File<T> { Path = relative, Items = new List<T>() };
                ParseInto(file, json);
                result.Add(file);
            }

            result.Sort((a, b) => string.CompareOrdinal(a.Path, b.Path));
            return result;
        }

        private static void ParseInto<T>(File<T> file, string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return;

            JToken root;
            try
            {
                root = JToken.Parse(json);
            }
            catch (Exception ex)
            {
                Log.Error("parse " + file.Path + ": invalid JSON - " + ex.Message);
                return;
            }

            JsonSerializer serializer = JsonSerializer.Create(Settings);

            // A lone object is treated as a one-element list.
            if (!(root is JArray array))
            {
                TryAdd(file, root, serializer);
                return;
            }

            for (int i = 0; i < array.Count; i++)
                TryAdd(file, array[i], serializer, i);
        }

        private static void TryAdd<T>(File<T> file, JToken token, JsonSerializer serializer, int index = -1)
        {
            string where = index < 0 ? file.Path : file.Path + "[" + index + "]";
            try
            {
                T item = token.ToObject<T>(serializer);
                if (item != null) file.Items.Add(item);
            }
            catch (Exception ex)
            {
                // Report the entry, keep the rest of the file.
                Log.Error("parse " + where + ": " + ex.Message);
            }
        }

        /// <summary>
        /// Reads any embedded content file by its content-relative path, e.g.
        /// "docs/nk_notebook.md". Used by doc BodyFile; JSON uses LoadFolder instead.
        /// </summary>
        public static string ReadContentText(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return null;

            string wanted = relativePath.Replace('\\', '/').TrimStart('/');
            string dotted = ("Content." + wanted).Replace('/', '.');

            foreach (string resource in Assembly.GetManifestResourceNames())
            {
                if (!resource.EndsWith(dotted, StringComparison.OrdinalIgnoreCase)) continue;
                string text = ReadResource(resource);
                if (!string.IsNullOrEmpty(text)) return text;
            }

            return null;
        }

        private static string ReadResource(string resource)
        {
            try
            {
                using (Stream stream = Assembly.GetManifestResourceStream(resource))
                {
                    if (stream == null) return null;
                    using (var reader = new StreamReader(stream, Encoding.UTF8))
                        return reader.ReadToEnd();
                }
            }
            catch (Exception ex)
            {
                Log.Error("read embedded " + resource + ": " + ex.Message);
                return null;
            }
        }

        /// <summary>"Nikke.Content.items.core.json" -> "items/core.json".</summary>
        private static string ToRelative(string resourceName)
        {
            const string marker = ".Content.";
            int index = resourceName.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (index < 0) return null;

            string tail = resourceName.Substring(index + marker.Length);
            if (!tail.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) return null;
            tail = tail.Substring(0, tail.Length - ".json".Length);

            // Embedded resource names flatten every path separator to '.', so
            // "items.nk_market.core" must become "items/nk_market/core". A single
            // replacement would mangle nested folders.
            string relative = tail.Replace('.', '/');
            return relative.IndexOf('/') <= 0 ? null : relative + ".json";
        }

        /// <summary>
        /// Diagnostic: every embedded file this loader recognises as content.
        /// ContentDb compares this against what it actually parsed, so a prefix or
        /// naming mistake shows up as one loud log line instead of "0 items".
        /// </summary>
        public static List<string> ContentResources()
        {
            var names = new List<string>();
            foreach (string resource in Assembly.GetManifestResourceNames())
            {
                string relative = ToRelative(resource);
                if (relative != null) names.Add(relative);
            }
            names.Sort(StringComparer.Ordinal);
            return names;
        }
    }

    /// <summary>
    /// Accepts a bare string where a List&lt;string&gt; is expected.
    ///
    /// Content JSON reads best when a single condition stays a single string:
    ///     "if": "flag:met_mira"
    /// but the C# model wants a list. Handling both here means authors never hit
    /// "Could not cast or convert from System.String to List`1".
    /// </summary>
    internal sealed class StringListConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType) => objectType == typeof(List<string>);

        public override bool CanWrite => false;

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            var list = new List<string>();
            JToken token = JToken.Load(reader);

            switch (token.Type)
            {
                case JTokenType.String:
                    list.Add((string)token);
                    break;

                case JTokenType.Array:
                    foreach (JToken child in token.Children())
                    {
                        if (child.Type == JTokenType.String) list.Add((string)child);
                        else if (child.Type != JTokenType.Null) list.Add(child.ToString());
                    }
                    break;

                case JTokenType.Null:
                case JTokenType.Undefined:
                    break;

                default:
                    list.Add(token.ToString());
                    break;
            }

            return list;
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            serializer.Serialize(writer, value);
        }
    }
}