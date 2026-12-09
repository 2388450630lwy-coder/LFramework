using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Internal;
using Game.Editor.Common;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    public sealed class RedDotMonitor : GameEditorWindow
    {
        private const string MenuPath = "游戏框架/红点/红点监控";
        private const string WindowTitle = "红点监控";
        private const double RefreshIntervalSeconds = 0.3d;
        private const float RefreshButtonWidth = 50f;
        private const float LiveToggleWidth = 50f;
        private const float SearchFieldWidth = 160f;
        private const float ClearSearchButtonWidth = 20f;
        private const float TreeIndentWidth = 14f;
        private const float ExpandButtonWidth = 14f;
        private const float ExpandButtonHeight = 16f;
        private const float MarkerWidth = 16f;
        private const float SelfColumnWidth = 55f;
        private const float TotalColumnWidth = 55f;
        private const float TypeColumnWidth = 75f;
        private const float ListenerColumnWidth = 65f;
        private const float DataColumnWidth = SelfColumnWidth + TotalColumnWidth + TypeColumnWidth
            + ListenerColumnWidth;

        private static readonly Color ActiveContentColor = new Color(0.9f, 0.2f, 0.2f);
        private static readonly Color InactiveContentColor = new Color(0.35f, 0.35f, 0.35f);

        private readonly HashSet<string> _collapsedPaths = new();

        private Vector2 _scrollPosition;
        private string _searchFilter = string.Empty;
        private bool _isAutoRefresh = true;
        private double _lastRefreshTime;
        private TreeNode _treeRoot;
        private int _totalNodeCount;
        private int _activeNodeCount;
        private string _status = "就绪";
        private string _statusContext = string.Empty;
        private GUIStyle _activeNameStyle;
        private GUIStyle _inactiveNameStyle;

        [MenuItem(MenuPath, false, 20)]
        public static void Open()
        {
            RedDotMonitor window = GetWindow<RedDotMonitor>();
            window.titleContent = new GUIContent(WindowTitle);
            window.minSize = window.MinWindowSize;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            EditorApplication.update += OnEditorTick;
        }

        private void OnDisable()
        {
            EditorApplication.update -= OnEditorTick;
        }

        protected override void DrawToolbar()
        {
            EditorToolbar.Draw(DrawToolbarActions, DrawToolbarSearch);
        }

        protected override void DrawContent()
        {
            if (!Application.isPlaying)
            {
                _status = "请进入 Play 模式";
                _statusContext = string.Empty;
                EditorGUILayout.HelpBox("请进入 Play 模式后查看红点树。", MessageType.Info);
                return;
            }

            if (RedDotCtrl.Instance == null)
            {
                _status = "RedDotCtrl 未初始化";
                _statusContext = string.Empty;
                EditorGUILayout.HelpBox("RedDotCtrl 尚未初始化。", MessageType.Warning);
                return;
            }

            BuildTree();
            _status = "就绪";
            _statusContext = $"节点 {_totalNodeCount}  激活 {_activeNodeCount}  根合计 {GetRootTotalCount()}";
            using (EditorPane.BeginContent())
            {
                DrawColumnHeader();
                DrawTree();
            }
        }

        protected override void DrawStatusBar()
        {
            EditorStatusBar.Draw(_status, extra: _statusContext);
        }

        private void OnEditorTick()
        {
            if (!_isAutoRefresh)
                return;

            if (EditorApplication.timeSinceStartup - _lastRefreshTime < RefreshIntervalSeconds)
                return;

            _lastRefreshTime = EditorApplication.timeSinceStartup;
            Repaint();
        }

        private void DrawToolbarActions()
        {
            _isAutoRefresh = EditorToolbar.Toggle(_isAutoRefresh, "实时", LiveToggleWidth);
            if (EditorToolbar.Button("刷新", RefreshButtonWidth))
                _collapsedPaths.Clear();
        }

        private void DrawToolbarSearch()
        {
            _searchFilter = EditorGUILayout.TextField(_searchFilter, EditorStyles.toolbarSearchField,
                GUILayout.Width(SearchFieldWidth));
            if (string.IsNullOrEmpty(_searchFilter))
                return;

            if (GUILayout.Button("✕", EditorStyles.toolbarButton, GUILayout.Width(ClearSearchButtonWidth)))
            {
                _searchFilter = string.Empty;
                GUI.FocusControl(null);
            }
        }

        private void DrawColumnHeader()
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("路径", EditorStyles.miniLabel);
            GUILayout.FlexibleSpace();
            GUILayout.Label("自身", EditorStyles.miniLabel, GUILayout.Width(SelfColumnWidth));
            GUILayout.Label("合计", EditorStyles.miniLabel, GUILayout.Width(TotalColumnWidth));
            GUILayout.Label("类型", EditorStyles.miniLabel, GUILayout.Width(TypeColumnWidth));
            GUILayout.Label("监听", EditorStyles.miniLabel, GUILayout.Width(ListenerColumnWidth));
            EditorGUILayout.EndHorizontal();
        }

        private void DrawTree()
        {
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);
            if (_treeRoot == null || _treeRoot.Children.Count == 0)
                EditorGUILayout.HelpBox("没有已注册的红点路径。请从 RedDotPathDefinition 重新生成注册代码。", MessageType.Info);
            else
            {
                int rowIndex = 0;
                foreach (TreeNode child in _treeRoot.Children)
                    DrawTreeNode(child, ref rowIndex);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawTreeNode(TreeNode node, ref int rowIndex)
        {
            bool isFilterMatch = string.IsNullOrEmpty(_searchFilter)
                || node.FullPath.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0;
            if (!isFilterMatch)
            {
                foreach (TreeNode child in node.Children)
                    DrawTreeNode(child, ref rowIndex);

                return;
            }

            bool isActive = node.TotalCount > 0;
            bool hasChildren = node.Children.Count > 0;
            Rect rowRect = EditorGUILayout.BeginHorizontal();
            rowIndex++;
            GUILayout.Space(node.Depth * TreeIndentWidth);
            if (hasChildren)
                DrawExpandButton(node);
            else
                GUILayout.Space(ExpandButtonWidth);

            DrawMarker(isActive);
            GUILayout.Label(node.Name, GetNameStyle(isActive));
            EditorGUILayout.EndHorizontal();
            DrawNodeValues(rowRect, node, isActive);

            if (!hasChildren || !node.IsExpanded)
                return;

            foreach (TreeNode child in node.Children)
                DrawTreeNode(child, ref rowIndex);
        }

        private void DrawExpandButton(TreeNode node)
        {
            string arrow = node.IsExpanded ? "▼" : "▶";
            if (!GUILayout.Button(arrow, EditorStyles.label, GUILayout.Width(ExpandButtonWidth), GUILayout.Height(ExpandButtonHeight)))
                return;

            node.IsExpanded = !node.IsExpanded;
            if (node.IsExpanded)
                _collapsedPaths.Remove(node.FullPath);
            else
                _collapsedPaths.Add(node.FullPath);
        }

        private static void DrawMarker(bool isActive)
        {
            Color previousColor = GUI.contentColor;
            GUI.contentColor = isActive ? ActiveContentColor : InactiveContentColor;
            GUILayout.Label("●", GUILayout.Width(MarkerWidth));
            GUI.contentColor = previousColor;
        }

        private static void DrawNodeValues(Rect rowRect, TreeNode node, bool isActive)
        {
            float columnX = rowRect.xMax - DataColumnWidth;
            float height = rowRect.height;
            DrawValue(new Rect(columnX, rowRect.y, SelfColumnWidth, height),
                node.SelfCount > 0 ? node.SelfCount.ToString() : "-", node.SelfCount > 0);
            DrawValue(new Rect(columnX + SelfColumnWidth, rowRect.y, TotalColumnWidth, height),
                isActive ? node.TotalCount.ToString() : "-", isActive);
            DrawValue(new Rect(columnX + SelfColumnWidth + TotalColumnWidth, rowRect.y, TypeColumnWidth, height),
                node.DisplayType != RedDotType.None ? node.DisplayType.ToString() : "-",
                node.DisplayType != RedDotType.None);
            DrawValue(new Rect(columnX + SelfColumnWidth + TotalColumnWidth + TypeColumnWidth, rowRect.y,
                ListenerColumnWidth, height), node.ListenerCount > 0 ? node.ListenerCount.ToString() : "-",
                node.ListenerCount > 0);
        }

        private static void DrawValue(Rect rect, string text, bool isActive)
        {
            Color previousColor = GUI.contentColor;
            GUI.contentColor = isActive ? ActiveContentColor : InactiveContentColor;
            GUI.Label(rect, text);
            GUI.contentColor = previousColor;
        }

        private GUIStyle GetNameStyle(bool isActive)
        {
            if (isActive)
            {
                _activeNameStyle ??= new GUIStyle(EditorStyles.label) { fontStyle = FontStyle.Bold };
                return _activeNameStyle;
            }

            _inactiveNameStyle ??= new GUIStyle(EditorStyles.label);
            return _inactiveNameStyle;
        }

        private int GetRootTotalCount()
        {
            if (_treeRoot == null)
                return 0;

            int rootTotal = 0;
            foreach (TreeNode child in _treeRoot.Children)
                rootTotal += child.TotalCount;

            return rootTotal;
        }

        private void BuildTree()
        {
            RedDotDataStore dataStore = RedDotCtrl.Instance.Data;
            RedDotTrie trie = RedDotCtrl.Instance.Trie;
            if (dataStore == null || trie == null)
                return;

            _totalNodeCount = 0;
            _activeNodeCount = 0;
            _treeRoot = new TreeNode { Name = "Root", FullPath = string.Empty, Depth = -1 };
            Dictionary<int, TreeNode> nodeMap = new Dictionary<int, TreeNode>();
            for (int nodeIndex = 1; nodeIndex < trie.NodeCount; nodeIndex++)
            {
                if (!trie.IsActiveNode(nodeIndex))
                    continue;

                _totalNodeCount++;
                RedDotSegment segment = trie.GetSegment(nodeIndex);
                string name = SegmentName(segment, trie.IsStatic(nodeIndex));
                int totalCount = dataStore.GetTotalCount(nodeIndex);
                if (totalCount > 0)
                    _activeNodeCount++;

                nodeMap[nodeIndex] = new TreeNode
                {
                    Name = name,
                    SelfCount = dataStore.GetSelfCount(nodeIndex),
                    TotalCount = totalCount,
                    ListenerCount = dataStore.ListenerCount(nodeIndex),
                    DisplayType = dataStore.GetHighestType(nodeIndex, trie.GetStaticPath(nodeIndex)),
                    IsExpanded = true,
                };
            }

            foreach (KeyValuePair<int, TreeNode> pair in nodeMap)
            {
                int parentIndex = trie.GetParentIndex(pair.Key);
                if (parentIndex <= 0 || !nodeMap.TryGetValue(parentIndex, out TreeNode parent))
                    _treeRoot.Children.Add(pair.Value);
                else
                    parent.Children.Add(pair.Value);
            }

            for (int i = 0; i < _treeRoot.Children.Count; i++)
                FinishPath(_treeRoot.Children[i], string.Empty, 0);
        }

        private void FinishPath(TreeNode node, string parentPath, int depth)
        {
            node.Depth = depth;
            node.FullPath = string.IsNullOrEmpty(parentPath) ? node.Name : parentPath + "/" + node.Name;
            node.IsExpanded = !_collapsedPaths.Contains(node.FullPath);
            for (int i = 0; i < node.Children.Count; i++)
                FinishPath(node.Children[i], node.FullPath, depth + 1);
        }

        private static string SegmentName(RedDotSegment segment, bool isStatic)
        {
            if (!segment.IsText)
                return segment.Number.ToString();

            if (!isStatic)
                return segment.Text;

            int separator = segment.Text.LastIndexOf('_');
            return separator >= 0 ? segment.Text.Substring(separator + 1) : segment.Text;
        }

        private sealed class TreeNode
        {
            public string Name;
            public string FullPath;
            public int Depth;
            public int SelfCount;
            public int TotalCount;
            public int ListenerCount;
            public RedDotType DisplayType;
            public bool IsExpanded = true;
            public List<TreeNode> Children = new();
        }
    }
}
