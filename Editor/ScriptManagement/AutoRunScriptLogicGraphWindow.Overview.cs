using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityAutorun.Scripting;

internal sealed partial class AutoRunScriptLogicGraphWindow
{
    private const float OverviewNodeWidth = 250f;
    private const float OverviewColumnWidth = 382f;
    private const float OverviewRowHeight = 57f;

    [SerializeField] private Vector2 _overviewScroll;
    private List<List<AutoRunScriptReuseGraph.Node>> _overview;
    private int _overviewRows;

    private void DrawOverview()
    {
        if (_overview == null)
        {
            _overview = AutoRunScriptReuseGraph.Build(AutoRunScriptService.List());
            _overviewRows = 0;
            foreach (List<AutoRunScriptReuseGraph.Node> column in _overview)
                _overviewRows = Mathf.Max(_overviewRows, column.Count);
        }

        if (_overview.Count == 0)
        {
            EditorGUILayout.HelpBox("当前没有已注册的脚本。", MessageType.Info);
            return;
        }

        GUILayout.Label("全部脚本", EditorStyles.boldLabel);
        GUILayout.Label("箭头从被复用的脚本指向调用方。点击脚本查看它的调用顺序。", EditorStyles.wordWrappedMiniLabel);
        Rect viewport = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        var content = new Rect(0f, 0f, Padding + _overview.Count * OverviewColumnWidth, Padding + _overviewRows * OverviewRowHeight);
        _overviewScroll = GUI.BeginScrollView(viewport, _overviewScroll, content);

        if (Event.current.type == EventType.Repaint)
        {
            Handles.BeginGUI();
            DrawOverviewConnections();
            Handles.EndGUI();
        }

        string selectedId = null;
        foreach (List<AutoRunScriptReuseGraph.Node> column in _overview)
        {
            foreach (AutoRunScriptReuseGraph.Node node in column)
            {
                if (DrawOverviewNode(node))
                    selectedId = node.Id;
            }
        }
        GUI.EndScrollView();

        if (selectedId != null)
            OpenCallSequence(selectedId);
    }

    private void DrawOverviewConnections()
    {
        Color normal = EditorGUIUtility.isProSkin ? new Color(0.43f, 0.68f, 0.9f, 0.55f) : new Color(0.18f, 0.42f, 0.65f, 0.6f);
        Color warning = new Color(0.85f, 0.34f, 0.25f, 0.8f);
        foreach (List<AutoRunScriptReuseGraph.Node> column in _overview)
        {
            foreach (AutoRunScriptReuseGraph.Node source in column)
            {
                Rect from = GetOverviewRect(source);
                foreach (AutoRunScriptReuseGraph.Node caller in source.Callers)
                {
                    Rect to = GetOverviewRect(caller);
                    bool sameColumn = caller.Column == source.Column;
                    Color color = source.Definition == null || source.Unresolved || caller.Unresolved ? warning : normal;
                    Vector2 start = new Vector2(from.xMax, from.center.y);
                    Vector2 end = new Vector2(sameColumn ? to.xMax : to.xMin, to.center.y);
                    if (ReferenceEquals(source, caller))
                    {
                        start.y += 9f;
                        end.y -= 9f;
                    }
                    float tangent = sameColumn ? 58f : Mathf.Min(98f, (end.x - start.x) * 0.48f);
                    float entry = sameColumn ? tangent : -tangent;
                    Handles.DrawBezier(start, end, start + Vector2.right * tangent, end + Vector2.right * entry,
                        color, null, ConnectorWidth);
                    DrawOverviewArrow(end, sameColumn ? 1f : -1f, color);
                }
            }
        }
    }

    private static void DrawOverviewArrow(Vector2 end, float direction, Color color)
    {
        Color previous = Handles.color;
        Handles.color = color;
        Handles.DrawAAPolyLine(ConnectorWidth,
            new Vector3(end.x + direction * 6f, end.y - 4f), end,
            new Vector3(end.x + direction * 6f, end.y + 4f));
        Handles.color = previous;
    }

    private static bool DrawOverviewNode(AutoRunScriptReuseGraph.Node node)
    {
        Rect rect = GetOverviewRect(node);
        var definition = node.Definition;
        bool invalid = definition == null || node.Unresolved || !string.IsNullOrEmpty(definition.ValidationError);
        string id = string.IsNullOrWhiteSpace(node.Id) ? "（空 ID）" : node.Id;
        string name = definition == null ? "缺失依赖" : (definition.IsColdStartFlow ? "★ " : "") + (definition.Name ?? id);
        string tooltip = name + "\n" + id;
        if (invalid && definition != null)
            tooltip += "\n" + (definition.ValidationError ?? "循环依赖导致此脚本无法分层");

        bool clicked = false;
        using (new EditorGUI.DisabledScope(definition == null))
            clicked = GUI.Button(rect, new GUIContent("", tooltip), EditorStyles.helpBox);
        if (definition != null)
            EditorGUIUtility.AddCursorRect(rect, MouseCursor.Link);
        if (invalid)
            EditorGUI.DrawRect(new Rect(rect.x, rect.y + 2f, 3f, rect.height - 4f), new Color(0.9f, 0.34f, 0.25f));

        float labelWidth = rect.width - 16f;
        GUI.Label(new Rect(rect.x + 8f, rect.y + 4f, labelWidth, 18f), name, EditorStyles.boldLabel);
        string subtitle = node.Callers.Count > 1 ? node.Callers.Count + " 个调用方  ·  " + id : id;
        GUI.Label(new Rect(rect.x + 8f, rect.y + 22f, labelWidth, 16f), subtitle, EditorStyles.miniLabel);
        return clicked;
    }

    private static Rect GetOverviewRect(AutoRunScriptReuseGraph.Node node)
    {
        return new Rect(Padding + node.Column * OverviewColumnWidth,
            Padding + node.Row * OverviewRowHeight, OverviewNodeWidth, NodeHeight);
    }
}
