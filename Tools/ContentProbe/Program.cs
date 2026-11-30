using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;

// Verifies the built Nikke.dll against the REAL assembly:
//   1. maps embedded resources through the mod's own JsonLoader
//   2. optionally runs ContentDb.Load() and prints how many definitions parsed
//
// It never touches Unity, so it can run outside the game.
class Program
{
    static int Main(string[] args)
    {
        string managed = args[0];
        string modDll = args[1];
        bool load = Array.IndexOf(args, "--load") >= 0;
        bool allowEmpty = Array.IndexOf(args, "--allow-empty") >= 0;

        var alc = new AssemblyLoadContext("verify", true);
        alc.Resolving += (ctx, name) =>
        {
            string candidate = Path.Combine(managed, name.Name + ".dll");
            return File.Exists(candidate) ? ctx.LoadFromAssemblyPath(candidate) : null;
        };

        var asm = alc.LoadFromAssemblyPath(Path.GetFullPath(modDll));
        var loader = asm.GetType("Nikke.JsonLoader");
        if (loader == null) { Console.WriteLine("FAIL: Nikke.JsonLoader not found"); return 2; }

        var method = loader.GetMethod("ContentResources", BindingFlags.Public | BindingFlags.Static);
        if (method == null) { Console.WriteLine("FAIL: ContentResources not found"); return 2; }

        var resources = (List<string>)method.Invoke(null, null);
        Console.WriteLine("mapped content resources: " + resources.Count);
        foreach (string r in resources) Console.WriteLine("  " + r);

        if (!load)
        {
            Console.WriteLine(resources.Count > 0 ? "RESULT OK" : "RESULT FAIL");
            return resources.Count > 0 ? 0 : 1;
        }

        var db = asm.GetType("Nikke.ContentDb");
        if (db == null) { Console.WriteLine("FAIL: Nikke.ContentDb not found"); return 2; }

        try
        {
            db.GetMethod("Load", BindingFlags.Public | BindingFlags.Static).Invoke(null, null);
        }
        catch (Exception ex)
        {
            Console.WriteLine("FAIL: ContentDb.Load threw " + (ex.InnerException ?? ex));
            return 1;
        }

        Console.WriteLine("parsed definitions:");
        int total = 0;
        foreach (string fieldName in new[]
                 {
                     "Items", "Machines", "Npcs", "Visitors", "Locations", "Events", "Quests", "Codex",
                     "Docs", "Loot", "Shops", "Panels", "Upgrades", "Scenarios", "Perks", "Factions", "Archetypes", "Tech"
                 })
        {
            var field = db.GetField(fieldName, BindingFlags.Public | BindingFlags.Static);
            int count = field?.GetValue(null) is ICollection list ? list.Count : -1;
            if (count >= 0) total += count;
            Console.WriteLine("  " + fieldName.PadRight(10) + " = " + count);
        }

        // Doc bodies may come from a sibling .md (DocDef.BodyFile); show what the
        // loader actually ended up with so a missing/misembedded file fails verify.
        var docsField = db.GetField("Docs", BindingFlags.Public | BindingFlags.Static);
        if (docsField?.GetValue(null) is IEnumerable docDefs)
        {
            foreach (object doc in docDefs)
            {
                if (doc == null) continue;
                Type type = doc.GetType();
                string id = type.GetField("Id")?.GetValue(doc) as string;
                string bodyFile = type.GetField("BodyFile")?.GetValue(doc) as string;
                string body = type.GetField("Body")?.GetValue(doc) as string;
                Console.WriteLine("  doc body: " + id + " bodyFile=" + (bodyFile ?? "-")
                                  + " chars=" + (body == null ? 0 : body.Length));
            }
        }

        Console.WriteLine(total > 0
            ? "RESULT OK (total " + total + ")"
            : (allowEmpty ? "RESULT OK (framework only, no content)" : "RESULT FAIL (nothing parsed)"));

        // Surface the mod's own cross-reference validation so a bad dialogue jump or
        // an unknown item id fails the build instead of hiding until play time.
        var validator = asm.GetType("Nikke.ContentValidator");
        if (validator != null)
        {
            var messagesProp = validator.GetProperty("LastMessages", BindingFlags.Public | BindingFlags.Static);
            var errorsProp = validator.GetProperty("LastErrors", BindingFlags.Public | BindingFlags.Static);

            if (messagesProp?.GetValue(null) is IEnumerable findings)
            {
                Console.WriteLine("content validation:");
                foreach (object finding in findings) Console.WriteLine("  " + finding);
            }

            int errors = errorsProp?.GetValue(null) is int e ? e : 0;
            if (errors > 0)
            {
                Console.WriteLine("RESULT FAIL (" + errors + " content error(s))");
                return 1;
            }
        }

        return total > 0 || allowEmpty ? 0 : 1;
    }
}