using System;
using System.Collections.Generic;
using System.Linq;
using UnityAutorun.Scripting;

namespace UnityAutorun.Mcp.Tests
{
    internal static class ScriptCatalogTests
    {
        public static IEnumerable<(string Name, Action Test)> Cases()
        {
            yield return ("script categories recognize relative and absolute modern and legacy roots", SupportedRoots);
            yield return ("script categories reject traversal and matching prefix siblings", PathBoundaries);
            yield return ("script tree preserves deep root basic and unknown sources with accurate counts", TreeGroups);
            yield return ("script category search matches directories metadata and kind without losing ancestors", Search);
            yield return ("script labels distinguish repeated names by stable ID", DuplicateNames);
            yield return ("host basic scripts retain directories while kind filters remain accurate", HostBasicDirectories);
            yield return ("script menu uses one business category above each script", MenuPaths);
            yield return ("script logic graph connects ordered siblings and nests their own dependencies", LogicGraphChain);
            yield return ("script logic graph shows invalid references and can collapse individual branches", LogicGraphInvalidReferences);
            yield return ("all-script tree places each script once and represents shared callers as leaf references", SharedScriptOverview);
            yield return ("all-script graph retains isolated scripts, missing dependencies, and cycles", InvalidScriptOverview);
            yield return ("script menu stars only valid cold-start business flows", ColdStartMenuBadge);
        }

        private static void SupportedRoots()
        {
            Equal("Startup/Login", AutoRunScriptCatalogTree.GetDirectoryPath(
                "Assets/Editor/AutorunScripts/Startup/Login/Start.cs", "/project"));
            Equal("Multiplayer/HeldItems", AutoRunScriptCatalogTree.GetDirectoryPath(
                "E:\\Project\\Assets\\Editor\\AutorunScripts\\Multiplayer\\HeldItems\\Flow.cs", "e:/project/"));
            Equal("Startup/Popups", AutoRunScriptCatalogTree.GetDirectoryPath(
                "/project/Assets/AutorunScripts/Editor/Startup/Popups/Close.cs", "/project"));
            Equal("", AutoRunScriptCatalogTree.GetDirectoryPath("./Assets/Editor/AutorunScripts/Root.cs", "/project"));
        }

        private static void PathBoundaries()
        {
            foreach (string path in new[]
            {
                "Assets/Editor/AutorunScriptsOther/Flow.cs",
                "Assets/Editor/AutorunScripts/../Outside/Flow.cs",
                "Assets/AutorunScripts/Editor/../../Outside/Flow.cs",
                "/project-other/Assets/Editor/AutorunScripts/Flow.cs",
                "/other/Assets/Editor/AutorunScripts/Flow.cs",
                "Assets/Editor/AutorunScripts/Flow.cs.meta",
                "Packages/package/Flow.cs"
            }) Equal(null, AutoRunScriptCatalogTree.GetDirectoryPath(path, "/project"));
        }

        private static void TreeGroups()
        {
            var definitions = new[]
            {
                Definition("deep", "Assets/Editor/AutorunScripts/Multiplayer/Items/Flows/Deep.cs"),
                Definition("legacy", "Assets/AutorunScripts/Editor/Multiplayer/Items/Legacy.cs"),
                Definition("root", "Assets/Editor/AutorunScripts/Root.cs"),
                Definition("unknown", null),
                Definition("basic", "Packages/tool/Basic.cs", AutoRunScriptKind.Basic)
            };
            AutoRunScriptCatalogTree tree = AutoRunScriptCatalogTree.Build(definitions, "/project");
            Equal(5, tree.Root.ScriptCount);
            Equal(5, tree.Scripts.Count);
            Equal("root", tree.Root.Scripts.Single().Definition.Id);
            AutoRunScriptCategory multiplayer = tree.Root.Children.Single(category => category.Name == "Multiplayer");
            Equal(2, multiplayer.ScriptCount);
            Equal(1, multiplayer.Children.Single().Children.Single().ScriptCount);
            Equal("legacy", multiplayer.Children.Single().Scripts.Single().Definition.Id);
            Equal("unknown", tree.Root.Children.Single(category => category.Name == "Other").Scripts.Single().Definition.Id);
            Equal("basic", tree.Root.Children.Single(category => category.Name == "Basic").Scripts.Single().Definition.Id);
            Equal(5, Flatten(tree.Root).Count());
        }

        private static void Search()
        {
            AutoRunScriptDefinition matching = Definition("network.exchange", "Assets/Editor/AutorunScripts/Multiplayer/HeldItems/Flow.cs");
            matching.Name = "Switch object";
            matching.Description = "Uses the real inventory";
            var definitions = new[]
            {
                matching,
                Definition("login", "Assets/Editor/AutorunScripts/Startup/Login/Flow.cs"),
                Definition("basic", "Packages/tool/Flow.cs", AutoRunScriptKind.Basic)
            };
            foreach (string query in new[] { "multiplayer/helditems", "Multiplayer\\HeldItems", "exchange", "SWITCH OBJECT", "real inventory" })
            {
                AutoRunScriptCatalogTree tree = AutoRunScriptCatalogTree.Build(definitions, "/project", query, AutoRunScriptKind.Business);
                Equal(1, tree.Root.ScriptCount);
                Equal("network.exchange", tree.Scripts.Single().Definition.Id);
                Equal("Multiplayer", tree.Root.Children.Single().Name);
                Equal("HeldItems", tree.Root.Children.Single().Children.Single().Name);
            }
            Equal(0, AutoRunScriptCatalogTree.Build(definitions, "/project", "inventory", AutoRunScriptKind.Basic).Scripts.Count);
            Equal(1, AutoRunScriptCatalogTree.Build(definitions, "/project", "Basic", AutoRunScriptKind.Basic).Scripts.Count);
        }

        private static void DuplicateNames()
        {
            AutoRunScriptDefinition first = Definition("a", "Assets/Editor/AutorunScripts/Startup/Login/A.cs");
            AutoRunScriptDefinition second = Definition("b", "Assets/Editor/AutorunScripts/Multiplayer/HeldItems/B.cs");
            first.Name = second.Name = "Run";
            AutoRunScriptCatalogTree tree = AutoRunScriptCatalogTree.Build(new[] { second, first }, "/project");
            Equal("Run [a]", tree.Scripts[0].Label);
            Equal("Run [b]", tree.Scripts[1].Label);
            Equal("a", first.Id);
            Equal("b", second.Id);
        }

        private static void HostBasicDirectories()
        {
            var definitions = new[]
            {
                Definition("record", "Assets/Editor/AutorunScripts/Audio/Recording/Record.cs", AutoRunScriptKind.Basic),
                Definition("package-basic", "Packages/tool/Basic.cs", AutoRunScriptKind.Basic),
                Definition("business", "Assets/Editor/AutorunScripts/Audio/Validation/Validate.cs")
            };
            AutoRunScriptCatalogTree basic = AutoRunScriptCatalogTree.Build(definitions, "/project", null, AutoRunScriptKind.Basic);
            Equal(2, basic.Scripts.Count);
            Equal("record", basic.Root.Children.Single(category => category.Name == "Audio")
                .Children.Single(category => category.Name == "Recording").Scripts.Single().Definition.Id);
            Equal("package-basic", basic.Root.Children.Single(category => category.Name == "Basic").Scripts.Single().Definition.Id);
            Equal(1, AutoRunScriptCatalogTree.Build(definitions, "/project", "Audio", AutoRunScriptKind.Basic).Scripts.Count);
            AutoRunScriptCatalogTree business = AutoRunScriptCatalogTree.Build(definitions, "/project", null, AutoRunScriptKind.Business);
            Equal("business", business.Scripts.Single().Definition.Id);
            Equal("Validation", business.Root.Children.Single().Children.Single().Name);
        }

        private static void MenuPaths()
        {
            AutoRunScriptDefinition first = Definition("a", "/project/Assets/Editor/AutorunScripts/牵手/游泳/双端/A.cs");
            AutoRunScriptDefinition second = Definition("b", "/project/Assets/AutorunScripts/Editor/牵手/滑冰/B.cs");
            first.Name = second.Name = "主端 / 客体";
            var definitions = new[]
            {
                first, second,
                Definition("root", "Assets/Editor/AutorunScripts/Root.cs"),
                Definition("unknown", null),
                Definition("builtin", "Packages/tool/Basic.cs", AutoRunScriptKind.Basic),
                Definition("host-basic", "Assets/Editor/AutorunScripts/音频/录音/Audio.cs", AutoRunScriptKind.Basic)
            };
            var paths = AutoRunScriptCatalogTree.Build(definitions, "/project").Scripts
                .ToDictionary(entry => entry.Definition.Id, entry => entry.MenuPath);
            Equal("牵手/主端 ∕ 客体 [a]", paths["a"]);
            Equal("牵手/主端 ∕ 客体 [b]", paths["b"]);
            Equal("其他/root", paths["root"]);
            Equal("其他/unknown", paths["unknown"]);
            Equal("基础/builtin", paths["builtin"]);
            Equal("音频/host-basic", paths["host-basic"]);
        }

        private static void LogicGraphChain()
        {
            var definitions = new[]
            {
                new AutoRunScriptDefinition { Id = "flow", Dependencies = new[] { "prepare", "act", "verify" } },
                new AutoRunScriptDefinition { Id = "act", Dependencies = new[] { "helper" } },
                new AutoRunScriptDefinition { Id = "helper" },
                new AutoRunScriptDefinition { Id = "prepare", Dependencies = new[] { "helper" } },
                new AutoRunScriptDefinition { Id = "verify" }
            };

            var nodes = AutoRunScriptLogicGraph.Build(definitions, "flow", new HashSet<string>());
            Equal("flow,prepare,helper,act,helper,verify", string.Join(",", nodes.Select(node => node.Id)));
            Equal("0,1,2,1,2,1", string.Join(",", nodes.Select(node => node.Depth)));
            Equal("-1,0,1,1,3,3", string.Join(",", nodes.Select(node => node.Predecessor)));
            Equal(false, nodes[4].IsCycle);
        }

        private static void LogicGraphInvalidReferences()
        {
            var definitions = new[]
            {
                new AutoRunScriptDefinition { Id = "flow", Dependencies = new[] { "child", "missing", "flow" } },
                new AutoRunScriptDefinition { Id = "child", Dependencies = new[] { "flow" } }
            };

            var nodes = AutoRunScriptLogicGraph.Build(definitions, "flow", new HashSet<string>());
            Equal(true, nodes[2].IsCycle);
            Equal(false, nodes[2].CanExpand);
            Equal(null, nodes[3].Definition);

            nodes = AutoRunScriptLogicGraph.Build(definitions, "flow", new HashSet<string> { nodes[1].Path });
            Equal("flow,child,missing,flow", string.Join(",", nodes.Select(node => node.Id)));
            Equal(true, nodes[3].IsCycle);
        }

        private static void SharedScriptOverview()
        {
            var definitions = new[]
            {
                new AutoRunScriptDefinition { Id = "joined", Dependencies = new[] { "first", "second" } },
                new AutoRunScriptDefinition { Id = "second", Dependencies = new[] { "startup" } },
                new AutoRunScriptDefinition { Id = "first", Dependencies = new[] { "startup", "startup" } },
                new AutoRunScriptDefinition { Id = "startup", Dependencies = new[] { "prepare" } },
                new AutoRunScriptDefinition { Id = "prepare" }
            };

            var graph = AutoRunScriptReuseGraph.Build(definitions);
            var prepare = graph.Roots.Single();
            Equal("prepare", prepare.Id);
            var startup = prepare.Children.Single();
            Equal("startup", startup.Id);
            Equal(2, startup.CallerCount);
            Equal("first,second", string.Join(",", startup.Children.Select(branch => branch.Id)));
            var joined = startup.Children[0].Children.Single();
            var reference = startup.Children[1].Children.Single();
            Equal("joined", joined.Id);
            Equal("joined", reference.Id);
            Equal(false, joined.IsReference);
            Equal(true, reference.IsReference);
            Equal(0, reference.Children.Count);
        }

        private static void InvalidScriptOverview()
        {
            var definitions = new[]
            {
                new AutoRunScriptDefinition { Id = "standalone" },
                new AutoRunScriptDefinition { Id = "broken", Dependencies = new[] { "missing" } },
                new AutoRunScriptDefinition { Id = "one", Dependencies = new[] { "two" } },
                new AutoRunScriptDefinition { Id = "two", Dependencies = new[] { "one" } },
                new AutoRunScriptDefinition { Id = "blocked", Dependencies = new[] { "two", "broken" } }
            };

            var graph = AutoRunScriptReuseGraph.Build(definitions);
            Equal("standalone", graph.Standalone.Single().Id);
            var missing = graph.Roots.Single(node => node.Id == "missing");
            Equal(null, missing.Definition);
            Equal("broken", missing.Children.Single().Id);
            var unresolved = graph.Roots.Where(node => node.Id != "missing").ToArray();
            Equal("two,one,blocked", string.Join(",", unresolved.Select(node => node.Id)));
            Equal(true, unresolved.All(node => node.Unresolved));
            Equal(true, unresolved.SelectMany(node => node.Children).All(node => node.IsReference && node.Children.Count == 0));
        }

        private static void ColdStartMenuBadge()
        {
            var definitions = new[]
            {
                new AutoRunScriptDefinition { Id = "cold", Name = "冷启动", PreparePlayMode = true },
                new AutoRunScriptDefinition { Id = "warm", Name = "运行中" },
                new AutoRunScriptDefinition { Id = "broken", Name = "未通过校验", PreparePlayMode = true, ValidationError = "error" },
                new AutoRunScriptDefinition { Id = "base", Name = "基础准备", PreparePlayMode = true, Kind = AutoRunScriptKind.Basic }
            };
            var menu = AutoRunScriptCatalogTree.Build(definitions, null).Scripts.ToDictionary(entry => entry.Definition.Id);
            Equal("其他/★ 冷启动", menu["cold"].MenuPath);
            Equal("其他/运行中", menu["warm"].MenuPath);
            Equal("其他/未通过校验", menu["broken"].MenuPath);
            Equal("基础/基础准备", menu["base"].MenuPath);
        }

        private static IEnumerable<AutoRunScriptCatalogEntry> Flatten(AutoRunScriptCategory category)
        {
            foreach (AutoRunScriptCatalogEntry entry in category.Scripts) yield return entry;
            foreach (AutoRunScriptCategory child in category.Children)
                foreach (AutoRunScriptCatalogEntry entry in Flatten(child)) yield return entry;
        }

        private static AutoRunScriptDefinition Definition(string id, string sourcePath, AutoRunScriptKind kind = AutoRunScriptKind.Business)
        {
            return new AutoRunScriptDefinition { Id = id, Name = id, Kind = kind, SourcePath = sourcePath };
        }

        private static void Equal<T>(T expected, T actual)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new InvalidOperationException("Expected '" + expected + "' but found '" + actual + "'.");
        }
    }
}
