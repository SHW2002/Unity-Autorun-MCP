using System;
using System.Collections.Generic;

namespace UnityAutorun.Scripting
{
    internal static class AutoRunScriptReuseGraph
    {
        internal static List<List<Node>> Build(IEnumerable<AutoRunScriptDefinition> definitions)
        {
            var nodes = new Dictionary<string, Node>(StringComparer.Ordinal);
            foreach (AutoRunScriptDefinition definition in definitions)
            {
                if (definition != null && !string.IsNullOrWhiteSpace(definition.Id) && !nodes.ContainsKey(definition.Id))
                    nodes.Add(definition.Id, new Node(definition.Id, definition));
            }

            var registered = new List<Node>(nodes.Values);
            var pending = new Dictionary<Node, int>();
            foreach (Node caller in registered)
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (string declaredId in caller.Definition.Dependencies ?? Array.Empty<string>())
                {
                    string id = declaredId ?? "";
                    if (!seen.Add(id))
                        continue;
                    if (!nodes.TryGetValue(id, out Node dependency))
                    {
                        dependency = new Node(id, null);
                        nodes.Add(id, dependency);
                    }
                    dependency.Callers.Add(caller);
                }
                pending.Add(caller, seen.Count);
            }

            var ready = new Queue<Node>();
            foreach (Node node in nodes.Values)
            {
                if (node.Definition == null || pending[node] == 0)
                    ready.Enqueue(node);
            }

            var columns = new List<List<Node>>();
            while (ready.Count > 0)
            {
                Node dependency = ready.Dequeue();
                if (dependency.Column == columns.Count)
                    columns.Add(new List<Node>());
                columns[dependency.Column].Add(dependency);

                foreach (Node caller in dependency.Callers)
                {
                    caller.Column = Math.Max(caller.Column, dependency.Column + 1);
                    if (--pending[caller] == 0)
                        ready.Enqueue(caller);
                }
            }

            // Keep cycles and their blocked callers visible when no topological order exists.
            var unresolved = new List<Node>();
            foreach (Node node in registered)
            {
                if (pending[node] == 0)
                    continue;
                node.Column = columns.Count;
                node.Unresolved = true;
                unresolved.Add(node);
            }
            if (unresolved.Count > 0)
                columns.Add(unresolved);

            foreach (List<Node> column in columns)
            {
                column.Sort(CompareNodes);
                for (int row = 0; row < column.Count; row++)
                    column[row].Row = row;
            }
            return columns;
        }

        private static int CompareNodes(Node left, Node right)
        {
            int byCallers = right.Callers.Count.CompareTo(left.Callers.Count);
            if (byCallers != 0)
                return byCallers;
            int byName = string.Compare(left.Definition?.Name ?? left.Id, right.Definition?.Name ?? right.Id,
                StringComparison.OrdinalIgnoreCase);
            return byName != 0 ? byName : string.CompareOrdinal(left.Id, right.Id);
        }

        internal sealed class Node
        {
            internal readonly string Id;
            internal readonly AutoRunScriptDefinition Definition;
            internal readonly List<Node> Callers = new List<Node>();
            internal int Column;
            internal int Row;
            internal bool Unresolved;

            internal Node(string id, AutoRunScriptDefinition definition)
            {
                Id = id;
                Definition = definition;
            }
        }
    }
}
