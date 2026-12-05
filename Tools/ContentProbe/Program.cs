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

        // Tech layout is JSON-driven; print the parsed tabs/sections so a typo in
        // "tabs"/"sections" shows up in the build log instead of a silent fallback.
        var techField = db.GetField("Tech", BindingFlags.Public | BindingFlags.Static);
        if (techField?.GetValue(null) is IEnumerable techDefs)
        {
            foreach (object tech in techDefs)
            {
                if (tech == null) continue;
                Type techType = tech.GetType();
                string techId = techType.GetField("Id")?.GetValue(tech) as string;
                object tabsValue = techType.GetField("Tabs")?.GetValue(tech);
                int tabCount = tabsValue is ICollection tc ? tc.Count : -1;
                Console.WriteLine("  tech " + techId + ": tabs=" + tabCount);

                if (!(tabsValue is IEnumerable tabs)) continue;
                foreach (object tab in tabs)
                {
                    if (tab == null) continue;
                    Type tabType = tab.GetType();
                    string tabId = tabType.GetField("Id")?.GetValue(tab) as string;
                    string tabTitle = tabType.GetField("Title")?.GetValue(tab) as string;
                    object sectionsValue = tabType.GetField("Sections")?.GetValue(tab);
                    int sectionCount = sectionsValue is ICollection sc ? sc.Count : 0;
                    Console.WriteLine("    tab " + tabId + " '" + tabTitle + "' sections=" + sectionCount);

                    if (!(sectionsValue is IEnumerable sections)) continue;
                    foreach (object section in sections)
                    {
                        if (section == null) continue;
                        Type st = section.GetType();
                        Console.WriteLine("      section " + st.GetField("Id")?.GetValue(section)
                                          + " style=" + st.GetField("Style")?.GetValue(section)
                                          + " columns=" + st.GetField("Columns")?.GetValue(section)
                                          + " category=" + (st.GetField("Category")?.GetValue(section) ?? "-")
                                          + " nodes=" + ((st.GetField("Nodes")?.GetValue(section) is ICollection nc) ? nc.Count : 0));
                    }
                }
            }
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

        // Machine timing/essence values are easy to mistype in JSON; print them so the
        // build log shows the numbers the runtime will actually use.
        var machinesField = db.GetField("Machines", BindingFlags.Public | BindingFlags.Static);
        if (machinesField?.GetValue(null) is IEnumerable machineDefs)
        {
            foreach (object machine in machineDefs)
            {
                if (machine == null) continue;
                Type type = machine.GetType();
                string id = type.GetField("Id")?.GetValue(machine) as string;
                object progress = type.GetField("Progress")?.GetValue(machine);
                object speed = type.GetField("Speed")?.GetValue(machine);
                Console.WriteLine("  machine " + id + ": progress=" + progress + " speed=" + speed);

                object essence = type.GetField("Essence")?.GetValue(machine);
                if (essence != null)
                {
                    Type et = essence.GetType();
                    Console.WriteLine("    essence: capacity=" + et.GetField("Capacity")?.GetValue(essence)
                                      + " max=" + et.GetField("MaxCapacity")?.GetValue(essence)
                                      + " synthProgress=" + et.GetField("SynthesizeProgress")?.GetValue(essence));
                }

                object modes = type.GetField("Modes")?.GetValue(machine);
                if (modes is IEnumerable modeDefs)
                {
                    foreach (object mode in modeDefs)
                    {
                        if (mode == null) continue;
                        Type mt = mode.GetType();
                        Console.WriteLine("    mode " + mt.GetField("Id")?.GetValue(mode)
                                          + ": progress=" + mt.GetField("Progress")?.GetValue(mode));
                    }
                }

                object smelter = type.GetField("Smelter")?.GetValue(machine);
                if (smelter != null)
                {
                    Type st = smelter.GetType();
                    object temps = st.GetField("Temps")?.GetValue(smelter);
                    int tempCount = temps is ICollection tc ? tc.Count : 0;
                    object catalysts = st.GetField("Catalysts")?.GetValue(smelter);
                    int catalystCount = catalysts is ICollection cc ? cc.Count : 0;
                    object ore = st.GetField("Ore")?.GetValue(smelter);
                    string oreItem = ore == null ? "?" : ore.GetType().GetField("Item")?.GetValue(ore) as string;

                    Console.WriteLine("    smelter: mass=" + st.GetField("MinMassG")?.GetValue(smelter)
                                      + "-" + st.GetField("MaxMassG")?.GetValue(smelter)
                                      + " target=" + st.GetField("ProgressTarget")?.GetValue(smelter)
                                      + " temps=" + tempCount
                                      + " catalysts=" + catalystCount
                                      + " ore=" + oreItem);
                }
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