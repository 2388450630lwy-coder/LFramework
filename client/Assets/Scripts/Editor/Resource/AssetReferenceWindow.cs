using System;
using System.Collections.Generic;
using Game.Editor.Common;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    public sealed class AssetReferenceWindow : GameEditorWindow
    {
        private const string MenuPath = "游戏框架/资源/资源引用";
        private const string WindowTitle = "资源引用";
        private const float RefreshButtonWidth = 50f;
        private const float ModeButtonWidth = 64f;
        private const float SearchWidth = 200f;

        private enum ReferenceViewMode
        {
            ReferencedBy,
            Dependencies
        }

        private readonly List<string> _targetPaths = new();
        private readonly List<string> _resultPaths = new();
        private readonly List<string> _filteredPaths = new();

        private ReferenceViewMode _viewMode = ReferenceViewMode.ReferencedBy;
        private bool _recursiveDependencies;
        private Vector2 _listScroll;
        private int _selectedIndex = -1;
        private string _search = string.Empty;
        private string _status = "就绪";
        private bool _isScanning;

        protected override bool HasLeftPane => true;

        [MenuItem(MenuPath, false, 31)]
        public static void OpenFromMenu()
        {
            var paths = new List<string>();
            UnityEngine.Object[] selected = Selection.objects;
            if (selected != null)
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < selected.Length; i++)
                {
                    string path = AssetDatabase.GetAssetPath(selected[i]);
                    if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.Ordinal))
                        continue;

                    if (seen.Add(path))
                        paths.Add(path);
                }
            }

            Open(paths);
        }

        public static void Open(IReadOnlyList<string> targetPaths)
        {
            var window = GetWindow<AssetReferenceWindow>();
            window.titleContent = new GUIContent(WindowTitle);
            window.minSize = window.MinWindowSize;
            window.SetTargets(targetPaths);
            window.RefreshScan();
        }

        private void SetTargets(IReadOnlyList<string> targetPaths)
        {
            _targetPaths.Clear();
            if (targetPaths == null)
                return;

            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < targetPaths.Count; i++)
            {
                string path = targetPaths[i];
                if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.Ordinal))
                    continue;

                if (seen.Add(path))
                    _targetPaths.Add(path);
            }

            _selectedIndex = -1;
        }

        protected override void DrawToolbar()
        {
            EditorToolbar.Draw(() =>
                {
                    using (new EditorGUI.DisabledScope(_isScanning))
                    {
                        if (EditorToolbar.Button("刷新", RefreshButtonWidth))
                            RefreshScan();
                    }

                    EditorToolbar.Space();
                    DrawViewModeToggle();
                    if (_viewMode == ReferenceViewMode.Dependencies)
                    {
                        EditorToolbar.Space();
                        bool recursive = EditorToolbar.Toggle(_recursiveDependencies, "递归", ModeButtonWidth);
                        if (recursive != _recursiveDependencies)
                        {
                            _recursiveDependencies = recursive;
                            RefreshScan();
                        }
                    }
                },
                () =>
                {
                    string nextSearch = EditorToolbar.DelayedTextField(_search, SearchWidth);
                    if (!string.Equals(nextSearch, _search, StringComparison.Ordinal))
                    {
                        _search = nextSearch;
                        RebuildFilteredList();
                    }

                    if (_targetPaths.Count > 0)
                    {
                        EditorToolbar.Space();
                        GUILayout.Label($"目标: {_targetPaths.Count}", EditorStyles.miniLabel);
                    }

                    GUILayout.Label($"条目: {_filteredPaths.Count}", EditorStyles.miniLabel);
                });
        }

        private void DrawViewModeToggle()
        {
            bool wasReferenced = _viewMode == ReferenceViewMode.ReferencedBy;
            bool wasDependencies = _viewMode == ReferenceViewMode.Dependencies;
            bool referencedPressed = EditorToolbar.Toggle(wasReferenced, "被引用", ModeButtonWidth);
            bool dependenciesPressed = EditorToolbar.Toggle(wasDependencies, "依赖", ModeButtonWidth);

            ReferenceViewMode nextMode = _viewMode;
            if (referencedPressed && !wasReferenced)
                nextMode = ReferenceViewMode.ReferencedBy;
            else if (dependenciesPressed && !wasDependencies)
                nextMode = ReferenceViewMode.Dependencies;

            if (nextMode == _viewMode)
                return;

            _viewMode = nextMode;
            RefreshScan();
        }

        protected override void DrawLeftPane()
        {
            if (_targetPaths.Count == 0)
            {
                EditorGUILayout.HelpBox("在 Project 中选中资源后，使用右键「资源引用窗口」打开，或从菜单带入当前选中。", MessageType.Info);
                return;
            }

            if (_filteredPaths.Count == 0 && !_isScanning)
            {
                string hint = _viewMode == ReferenceViewMode.ReferencedBy
                    ? "未找到引用这些资源的其他资源。"
                    : "未找到依赖项。";
                EditorGUILayout.HelpBox(hint, MessageType.Info);
                return;
            }

            _listScroll = EditorGUILayout.BeginScrollView(_listScroll, GUILayout.ExpandHeight(true));
            for (int i = 0; i < _filteredPaths.Count; i++)
            {
                string path = _filteredPaths[i];
                string label = System.IO.Path.GetFileName(path);
                if (GUILayout.Toggle(_selectedIndex == i, label, EditorStyles.toolbarButton))
                    _selectedIndex = i;
            }

            EditorGUILayout.EndScrollView();
        }

        protected override void DrawContent()
        {
            if (_targetPaths.Count == 0)
                return;

            EditorGUILayout.LabelField("目标资源", EditorStyles.boldLabel);
            for (int i = 0; i < _targetPaths.Count; i++)
            {
                string path = _targetPaths[i];
                UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
                EditorGUILayout.ObjectField(asset, typeof(UnityEngine.Object), false);
                EditorGUILayout.SelectableLabel(path, EditorStyles.miniLabel, GUILayout.Height(16f));
            }

            if (_selectedIndex < 0 || _selectedIndex >= _filteredPaths.Count)
            {
                EditorGUILayout.HelpBox("在左侧列表选择条目查看路径并定位。", MessageType.Info);
                return;
            }

            string selectedPath = _filteredPaths[_selectedIndex];
            UnityEngine.Object selectedAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(selectedPath);
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("当前条目", EditorStyles.boldLabel);
            EditorGUILayout.ObjectField(selectedAsset, typeof(UnityEngine.Object), false);
            EditorGUILayout.SelectableLabel(selectedPath, EditorStyles.textField, GUILayout.Height(36f));

            EditorGUILayout.Space(4f);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("定位", GUILayout.Width(80f)))
                    PingAsset(selectedPath);

                if (GUILayout.Button("选中", GUILayout.Width(80f)))
                    SelectAsset(selectedPath);
            }
        }

        protected override void DrawStatusBar()
        {
            EditorStatusBar.Draw(_status);
        }

        private void RefreshScan()
        {
            if (_targetPaths.Count == 0)
            {
                _resultPaths.Clear();
                RebuildFilteredList();
                _status = "未选择目标";
                return;
            }

            _isScanning = true;
            _status = "扫描中…";
            Repaint();

            try
            {
                if (_viewMode == ReferenceViewMode.Dependencies)
                {
                    _resultPaths.Clear();
                    _resultPaths.AddRange(AssetReferenceScanner.CollectDependencies(_targetPaths, _recursiveDependencies));
                    _status = $"依赖 {_resultPaths.Count} 项";
                }
                else
                {
                    _resultPaths.Clear();
                    _resultPaths.AddRange(AssetReferenceScanner.FindReferencers(_targetPaths, ReportReferencerProgress));
                    _status = $"被引用 {_resultPaths.Count} 项";
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                _isScanning = false;
                RebuildFilteredList();
            }
        }

        private void ReportReferencerProgress(float progress, string currentPath)
        {
            string title = "扫描被引用";
            string info = string.IsNullOrEmpty(currentPath) ? "完成" : currentPath;
            EditorUtility.DisplayProgressBar(title, info, progress);
        }

        private void RebuildFilteredList()
        {
            _filteredPaths.Clear();
            string filter = _search?.Trim() ?? string.Empty;
            for (int i = 0; i < _resultPaths.Count; i++)
            {
                string path = _resultPaths[i];
                if (filter.Length > 0
                    && path.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                _filteredPaths.Add(path);
            }

            if (_selectedIndex >= _filteredPaths.Count)
                _selectedIndex = _filteredPaths.Count > 0 ? 0 : -1;
        }

        private static void PingAsset(string assetPath)
        {
            UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);
            if (asset != null)
                EditorGUIUtility.PingObject(asset);
        }

        private static void SelectAsset(string assetPath)
        {
            UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);
            if (asset != null)
                Selection.activeObject = asset;
        }
    }
}