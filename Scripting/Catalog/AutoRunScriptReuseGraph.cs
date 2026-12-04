using System;
using System.Collections.Generic;

namespace UnityAutorun.Scripting
{
    internal sealed class AutoRunScriptReuseGraph
    {
        internal readonly List<Branch> Roots = new List<Branch>();
        internal readonly List<Branch> Standalone = new List<Branch>();

        internal static AutoRunScriptReuseGraph Build(IEnumerable<AutoRunScriptDefinition> definitions)
        {
            var nodes = new Dictionary<string, Script>(StringComparer.Ordinal);
            foreach (AutoRunScriptDefinition definition in definitions)
            {
                if (definition != null && !string.IsNullOrWhiteSpace(definition.Id) && !nodes.ContainsKey(definition.Id))
                    nodes.Add(definition.Id, new Script(definition.Id, definition));
            }

            foreach (Script caller in new List<Script>(nodes.Values))
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (string declaredId in caller.Branch.Definition.Dependencies ?? Array.Empty<string>())
                {
                    string id = declaredId ?? "";
                    if (!seen.Add(id))
                        continue;
                    if (!nodes.TryGetValue(id, out Script dependency))
                    {
                        dependency = new Script(id, null);
                        nodes.Add(id, dependency);
                    }
                    dependency.Callers.Add(caller);
                    caller.Dependencies.Add(dependency);
                }
                caller.PendingDependencies = caller.Dependencies.Count;
            }

            RankScripts(nodes.Values);
            var graph = new AutoRunScriptReuseGraph();
            foreach (Script script in nodes.Values)
            {
                Branch branch = script.Branch;
                branch.CallerCount = script.Callers.Count;
                branch.Unresolved = script.PendingDependencies > 0;
                Script parent = ChooseParent(script);
                if (parent != null)
                    parent.Branch.Children.Add(branch);
                else if (script.Dependencies.Count == 0 && script.Callers.Count == 0)
                    graph.Standalone.Add(branch);
                else
                    graph.Roots.Add(branch);

                // A caller's subtree belongs to one prerequisite. Other prerequisites show a leaf reference.
                foreach (Script dependency in script.Dependencies)
                {
                    if (dependency != parent)
                        dependency.Branch.Children.Add(new Branch(branch.Id, branch.Definition, isReference: true)
                        {
                            Unresolved = branch.Unresolved,
                        });
                }
            }

            graph.Roots.Sort(CompareBranches);
            graph.Standalone.Sort(CompareBranches);
            foreach (Script script in nodes.Values)
                script.Branch.Children.Sort(CompareBranches);
            return graph;
        }

        private static void RankScripts(IEnumerable<Script> scripts)
        {
            var ready = new Queue<Script>();
            foreach (Script script in scripts)
            {
                if (script.PendingDependencies == 0)
                    ready.Enqueue(script);
            }

            while (ready.Count > 0)
            {
                Script dependency = ready.Dequeue();
                foreach (Script caller in dependency.Callers)
                {
                    caller.Level = Math.Max(caller.Level, dependency.Level + 1);
                    if (--caller.PendingDependencies == 0)
                        ready.Enqueue(caller);
                }
            }
        }

        private static Script ChooseParent(Script script)
        {
            // Edges that cannot be ranked (cycles and their callers) are represented by leaf references.
            if (script.PendingDependencies > 0)
                return null;

            Script parent = null;
            foreach (Script dependency in script.Dependencies)
            {
                if (parent == null || dependency.Level > parent.Level
                    || (dependency.Level == parent.Level && dependency.Callers.Count > parent.Callers.Count))
                    parent = dependency;
            }
            return parent;
        }

        private static int CompareBranches(Branch left, Branch right)
        {
            int byReference = left.IsReference.CompareTo(right.IsReference);
            if (byReference != 0)
                return byReference;
            int byCallers = right.CallerCount.CompareTo(left.CallerCount);
            if (byCallers != 0)
                return byCallers;
            int byName = string.Compare(left.Definition?.Name ?? left.Id, right.Definition?.Name ?? right.Id,
                StringComparison.OrdinalIgnoreCase);
            return byName != 0 ? byName : string.CompareOrdinal(left.Id, right.Id);
        }

        private sealed class Script
        {
            internal readonly Branch Branch;
            internal readonly List<Script> Dependencies = new List<Script>();
            internal readonly List<Script> Callers = new List<Script>();
            internal int PendingDependencies;
            internal int Level;

            internal Script(string id, AutoRunScriptDefinition definition)
            {
                Branch = new Branch(id, definition);
            }
        }

        internal sealed class Branch
        {
            internal readonly string Id;
            internal readonly AutoRunScriptDefinition Definition;
            internal readonly bool IsReference;
            internal readonly List<Branch> Children = new List<Branch>();
            internal int CallerCount;
            internal bool Unresolved;

            internal Branch(string id, AutoRunScriptDefinition definition, bool isReference = false)
            {
                Id = id;
                Definition = definition;
                IsReference = isReference;
            }
        }
    }
}
