using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityAutorun.Scripting;

internal sealed partial class AutoRunScriptLogicGraphWindow
{
    private const float TreeIndent = 55f;
    private const float TreeBranchOffset = 18f;
    private const float StandaloneHeadingHeight = 26f;

    [SerializeField] private Vector2 _overviewScroll;
    private readonly HashSet<string> _collapsedBranches = new HashSet<string>(StringComparer.Ordinal);
    private readonly List<TreeRow> _treeRows = new List<TreeRow>();
    private AutoRunScriptReuseGraph _overview;
    private bool _treeLayoutDirty = true;
    private float _treeWidth;
    private float _treeHeight;

    private void DrawOverview()
    {
        if (_overview == null)
        {
            _overview = AutoRunScriptReuseGraph.Build(AutoRunScriptService.List());
            _treeLayoutDirty = true;
        }
        if (_treeLayoutDirty)
            LayoutTree();

        if (_treeRows.Count == 0 && _overview.Standalone.Count == 0)
        {
            EditorGUILayout.HelpBox("当前没有已注册的脚本。", MessageType.Info);
            return;
        }

        GUILayout.Label("沿分支向下查看调用方。↗ 是同一脚本在其他分支上的引用。点击卡片查看调用顺序。",
            EditorStyles.wordWrappedMiniLabel);
        Rect viewport = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        float visibleWidth = viewport.width - ScrollbarWidth;
        int standaloneColumns = Mathf.Max(1, Mathf.FloorToInt((visibleWidth - Padding) / (CardWidth + Padding)));
        int standaloneRows = (_overview.Standalone.Count + standaloneColumns - 1) / standaloneColumns;
        float height = _treeHeight + (standaloneRows == 0 ? 0f : StandaloneHeadingHeight + standaloneRows * RowHeight);

        string selection = null;
        _overviewScroll = GUI.BeginScrollView(viewport, _overviewScroll,
            new Rect(0f, 0f, Mathf.Max(visibleWidth, _treeWidth), height), false, true);
        if (Event.current.type == EventType.Repaint)
            DrawBranches();
        foreach (TreeRow row in _treeRows)
        {
            if (DrawOverviewCard(row.Branch, row.Rect))
                selection = row.Branch.Id;
        }

        if (standaloneRows > 0)
            GUI.Label(new Rect(Padding, _treeHeight, CardWidth, StandaloneHeadingHeight), "独立脚本", EditorStyles.boldLabel);
        for (int index = 0; index < _overview.Standalone.Count; index++)
        {
            AutoRunScriptReuseGraph.Branch script = _overview.Standalone[index];
            var rect = new Rect(Padding + index % standaloneColumns * (CardWidth + Padding),
                _treeHeight + StandaloneHeadingHeight + index / standaloneColumns * RowHeight, CardWidth, CardHeight);
            if (DrawOverviewCard(script, rect))
                selection = script.Id;
        }
        GUI.EndScrollView();

        if (selection != null)
            OpenCallSequence(selection);
    }

    private void LayoutTree()
    {
        _treeRows.Clear();
        _treeWidth = CardWidth + 2f * Padding;
        _treeHeight = Padding;
        var pending = new Stack<(AutoRunScriptReuseGraph.Branch Branch, int Depth, int Parent)>();
        for (int index = _overview.Roots.Count - 1; index >= 0; index--)
            pending.Push((_overview.Roots[index], 0, -1));

        while (pending.Count > 0)
        {
            var item = pending.Pop();
            int index = _treeRows.Count;
            if (item.Parent >= 0)
                _treeRows[item.Parent].LastChild = index;
            else if (index > 0)
                _treeHeight += Padding;

            var rect = new Rect(Padding + item.Depth * TreeIndent, _treeHeight, CardWidth, CardHeight);
            _treeRows.Add(new TreeRow(item.Branch, rect, item.Parent));
            _treeWidth = Mathf.Max(_treeWidth, rect.xMax + Padding);
            _treeHeight += RowHeight;
            if (_collapsedBranches.Contains(item.Branch.Id))
                continue;
            for (int child = item.Branch.Children.Count - 1; child >= 0; child--)
                pending.Push((item.Branch.Children[child], item.Depth + 1, index));
        }

        _treeLayoutDirty = false;
    }

    private void DrawBranches()
    {
        foreach (TreeRow row in _treeRows)
        {
            if (row.LastChild >= 0)
            {
                float end = _treeRows[row.LastChild].Rect.center.y;
                float trunk = row.Rect.x + TreeBranchOffset;
                EditorGUI.DrawRect(new Rect(trunk, row.Rect.yMax, ConnectorWidth, end - row.Rect.yMax), BranchColor);
            }

            if (row.Parent < 0)
                continue;
            float start = _treeRows[row.Parent].Rect.x + TreeBranchOffset;
            EditorGUI.DrawRect(new Rect(start, row.Rect.center.y, row.Rect.xMin - start, ConnectorWidth), BranchColor);
        }
    }

    private bool DrawOverviewCard(AutoRunScriptReuseGraph.Branch branch, Rect rect)
    {
        var definition = branch.Definition;
        bool invalid = definition == null || branch.Unresolved || !string.IsNullOrEmpty(definition.ValidationError);
        string id = string.IsNullOrWhiteSpace(branch.Id) ? "（空 ID）" : branch.Id;
        string name = definition == null ? "缺失依赖" : (definition.IsColdStartFlow ? "★ " : "") + (definition.Name ?? id);
        string tooltip = name + "\n" + id;
        if (invalid && definition != null)
            tooltip += "\n" + (definition.ValidationError ?? "依赖关系中有循环");
        string caption = branch.IsReference ? "↗ 引用" : branch.CallerCount > 0 ? branch.CallerCount + " 个调用方" : null;
        bool hasChildren = branch.Children.Count > 0;
        DrawScriptCard(rect, name, caption, tooltip, invalid, branch.IsReference);

        if (hasChildren)
        {
            bool expanded = !_collapsedBranches.Contains(branch.Id);
            var foldout = new Rect(rect.x + 7f, rect.yMax - 23f, 17f, 17f);
            if (EditorGUI.Foldout(foldout, expanded, GUIContent.none) != expanded)
            {
                if (expanded) _collapsedBranches.Add(branch.Id);
                else _collapsedBranches.Remove(branch.Id);
                _treeLayoutDirty = true;
                Repaint();
            }
        }

        var target = new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - (hasChildren ? 26f : 4f));
        using (new EditorGUI.DisabledScope(definition == null))
        {
            if (definition != null)
                EditorGUIUtility.AddCursorRect(target, MouseCursor.Link);
            return GUI.Button(target, new GUIContent("", tooltip), GUIStyle.none);
        }
    }

    private sealed class TreeRow
    {
        internal readonly AutoRunScriptReuseGraph.Branch Branch;
        internal readonly Rect Rect;
        internal readonly int Parent;
        internal int LastChild = -1;

        internal TreeRow(AutoRunScriptReuseGraph.Branch branch, Rect rect, int parent)
        {
            Branch = branch;
            Rect = rect;
            Parent = parent;
        }
    }
}
