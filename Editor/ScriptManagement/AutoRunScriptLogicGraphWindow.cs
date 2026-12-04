using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityAutorun.Scripting;

internal sealed partial class AutoRunScriptLogicGraphWindow : EditorWindow
{
    private const float Padding = 16f;
    private const float Indent = 36f;
    private const float CardWidth = 148f;
    private const float CardHeight = 92f;
    private const float RowHeight = CardHeight + 22f;
    private const float ScrollbarWidth = 18f;
    private const float ConnectorWidth = 2f;
    private static Color BranchColor => EditorGUIUtility.isProSkin
        ? new Color(0.43f, 0.68f, 0.9f, 0.75f)
        : new Color(0.18f, 0.42f, 0.65f, 0.8f);

    [SerializeField] private string _rootScriptId;
    [SerializeField] private Vector2 _scroll;
    private readonly HashSet<string> _collapsedPaths = new HashSet<string>(StringComparer.Ordinal);
    private List<AutoRunScriptLogicGraph.Node> _nodes;
    private GUIStyle _cardTitleStyle;
    private GUIStyle _cardFooterStyle;
    private int _maximumDepth;

    internal static void Open()
    {
        var window = GetWindow<AutoRunScriptLogicGraphWindow>("脚本逻辑图");
        window.ShowOverview();
    }

    private void OnEnable() { AutoRunScriptService.CatalogChanged += HandleCatalogChanged; }
    private void OnDisable() { AutoRunScriptService.CatalogChanged -= HandleCatalogChanged; }

    private void HandleCatalogChanged()
    {
        _overview = null;
        _collapsedPaths.Clear();
        InvalidateGraph();
    }

    private void InvalidateGraph()
    {
        _nodes = null;
        Repaint();
    }

    private void OnGUI()
    {
        if (string.IsNullOrEmpty(_rootScriptId))
        {
            DrawOverview();
            return;
        }

        if (GUILayout.Button("返回全部脚本"))
        {
            ShowOverview();
            return;
        }

        if (_nodes == null)
        {
            List<AutoRunScriptDefinition> definitions = AutoRunScriptService.List();
            _nodes = AutoRunScriptLogicGraph.Build(definitions, _rootScriptId, _collapsedPaths);
            _maximumDepth = 0;
            foreach (AutoRunScriptLogicGraph.Node node in _nodes)
                _maximumDepth = Math.Max(_maximumDepth, node.Depth);
        }

        if (_nodes.Count == 0)
        {
            EditorGUILayout.HelpBox("所选脚本未注册。", MessageType.Info);
            return;
        }

        EditorGUILayout.LabelField("箭头表示同级步骤的声明顺序，缩进表示子依赖。", EditorStyles.wordWrappedMiniLabel);
        Rect viewport = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        float width = Mathf.Max(viewport.width - ScrollbarWidth, CardWidth + _maximumDepth * Indent + 2f * Padding);
        var content = new Rect(0f, 0f, width, Padding + _nodes.Count * RowHeight);
        _scroll = GUI.BeginScrollView(viewport, _scroll, content, false, true);
        if (Event.current.type == EventType.Repaint)
            DrawConnectors();

        bool collapseChanged = false;
        for (int index = 0; index < _nodes.Count; index++)
        {
            if (DrawNode(_nodes[index], GetNodeRect(index)))
                collapseChanged = true;
        }
        GUI.EndScrollView();
        if (collapseChanged)
            InvalidateGraph();
    }

    private void ShowOverview()
    {
        _rootScriptId = null;
        InvalidateGraph();
    }

    private void OpenCallSequence(string scriptId)
    {
        _rootScriptId = scriptId;
        _scroll = Vector2.zero;
        _collapsedPaths.Clear();
        InvalidateGraph();
    }

    private void DrawConnectors()
    {
        Color color = BranchColor;
        for (int index = 1; index < _nodes.Count; index++)
        {
            AutoRunScriptLogicGraph.Node node = _nodes[index];
            Rect source = GetNodeRect(node.Predecessor);
            Rect target = GetNodeRect(index);
            float anchor = target.x + 15f;
            if (node.Predecessor == index - 1)
            {
                EditorGUI.DrawRect(new Rect(anchor, source.yMax, ConnectorWidth, target.y - source.yMax), color);
            }
            else
            {
                // Pass to the left of the previous step's expanded children.
                float gutter = target.x - 12f;
                float exit = source.yMax + 6f;
                float entry = target.y - 6f;
                EditorGUI.DrawRect(new Rect(anchor, source.yMax, ConnectorWidth, exit - source.yMax), color);
                EditorGUI.DrawRect(new Rect(gutter, exit, anchor - gutter, ConnectorWidth), color);
                EditorGUI.DrawRect(new Rect(gutter, exit, ConnectorWidth, entry - exit), color);
                EditorGUI.DrawRect(new Rect(gutter, entry, anchor - gutter + ConnectorWidth, ConnectorWidth), color);
                EditorGUI.DrawRect(new Rect(anchor, entry, ConnectorWidth, target.y - entry), color);
            }
            for (int tip = 0; tip < 4; tip++)
                EditorGUI.DrawRect(new Rect(anchor - 3f + tip, target.y - 4f + tip, 8f - 2f * tip, 1f), color);
        }
    }

    private bool DrawNode(AutoRunScriptLogicGraph.Node node, Rect rect)
    {
        bool invalid = node.Definition == null || node.IsCycle || node.AtDepthLimit;
        string id = string.IsNullOrWhiteSpace(node.Id) ? "（空 ID）" : node.Id;
        string name = node.Definition?.Name ?? id;
        string status = node.Definition == null ? "缺失依赖" : node.IsCycle ? "循环引用"
            : node.AtDepthLimit ? "达到展开深度上限" : null;
        string tooltip = name + "\n" + id + "\n" + (node.Definition?.Description ?? "");
        DrawScriptCard(rect, name, status, tooltip, invalid, isReference: false);

        if (!node.CanExpand)
            return false;
        bool expanded = !_collapsedPaths.Contains(node.Path);
        bool nextExpanded = EditorGUI.Foldout(new Rect(rect.x + 7f, rect.yMax - 23f, 17f, 17f), expanded, GUIContent.none);
        if (nextExpanded == expanded)
            return false;
        if (nextExpanded) _collapsedPaths.Remove(node.Path);
        else _collapsedPaths.Add(node.Path);
        return true;
    }

    private void DrawScriptCard(Rect rect, string title, string caption, string tooltip, bool invalid, bool isReference)
    {
        if (_cardTitleStyle == null)
        {
            _cardTitleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                clipping = TextClipping.Clip,
            };
            _cardFooterStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter };
        }

        GUI.Box(rect, new GUIContent("", tooltip), EditorStyles.helpBox);
        if (invalid || isReference)
        {
            Color accent = invalid ? new Color(0.9f, 0.34f, 0.25f) : BranchColor;
            EditorGUI.DrawRect(new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, 2f), accent);
        }
        var titleRect = new Rect(rect.x + 9f, rect.y + 8f, rect.width - 18f,
            rect.height - (caption == null ? 16f : 32f));
        GUI.Label(titleRect, new GUIContent(title, tooltip), _cardTitleStyle);
        if (caption != null)
        {
            var footer = new Rect(rect.x + 22f, rect.yMax - 24f, rect.width - 44f, 17f);
            GUI.Label(footer, new GUIContent(caption, tooltip), _cardFooterStyle);
        }
    }

    private Rect GetNodeRect(int index)
    {
        float x = Padding + _nodes[index].Depth * Indent;
        return new Rect(x, Padding + index * RowHeight, CardWidth, CardHeight);
    }
}
