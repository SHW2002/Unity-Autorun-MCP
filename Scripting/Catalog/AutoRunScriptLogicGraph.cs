using System;
using System.Collections.Generic;

namespace UnityAutorun.Scripting
{
    internal static class AutoRunScriptLogicGraph
    {
        private const int MaximumDepth = 64;

        internal static List<Node> Build(IEnumerable<AutoRunScriptDefinition> definitions, string rootId,
            ISet<string> collapsedPaths)
        {
            var byId = new Dictionary<string, AutoRunScriptDefinition>(StringComparer.Ordinal);
            foreach (AutoRunScriptDefinition definition in definitions)
            {
                if (definition != null && !string.IsNullOrWhiteSpace(definition.Id) && !byId.ContainsKey(definition.Id))
                    byId.Add(definition.Id, definition);
            }

            var nodes = new List<Node>();
            if (!string.IsNullOrWhiteSpace(rootId) && byId.ContainsKey(rootId))
                AddNode(rootId, "0", 0, -1, nodes, byId, collapsedPaths, new HashSet<string>(StringComparer.Ordinal));
            return nodes;
        }

        private static int AddNode(string id, string path, int depth, int predecessor,
            List<Node> nodes, Dictionary<string, AutoRunScriptDefinition> byId, ISet<string> collapsedPaths,
            HashSet<string> ancestors)
        {
            AutoRunScriptDefinition definition = null;
            if (id != null)
                byId.TryGetValue(id, out definition);

            var node = new Node(id, path, depth, predecessor, definition, ancestors.Contains(id));
            int index = nodes.Count;
            nodes.Add(node);
            if (!node.CanExpand || collapsedPaths.Contains(path))
                return index;

            ancestors.Add(id);
            int nextPredecessor = index;
            for (int step = 0; step < definition.Dependencies.Length; step++)
            {
                nextPredecessor = AddNode(definition.Dependencies[step], path + "/" + step, depth + 1,
                    nextPredecessor, nodes, byId, collapsedPaths, ancestors);
            }
            ancestors.Remove(id);
            return index;
        }

        internal sealed class Node
        {
            internal readonly string Id;
            internal readonly string Path;
            internal readonly int Depth;
            internal readonly int Predecessor;
            internal readonly AutoRunScriptDefinition Definition;
            internal readonly bool IsCycle;
            internal readonly bool AtDepthLimit;
            internal readonly bool CanExpand;

            internal Node(string id, string path, int depth, int predecessor, AutoRunScriptDefinition definition, bool isCycle)
            {
                Id = id;
                Path = path;
                Depth = depth;
                Predecessor = predecessor;
                Definition = definition;
                IsCycle = isCycle;
                bool hasChildren = (definition?.Dependencies?.Length ?? 0) > 0;
                AtDepthLimit = hasChildren && depth >= MaximumDepth && !isCycle;
                CanExpand = hasChildren && !AtDepthLimit && !isCycle;
            }
        }
    }
}
