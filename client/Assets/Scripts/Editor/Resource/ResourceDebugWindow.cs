using Game.Core;
using Game.Editor.Common;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    public sealed class ResourceDebugWindow : GameEditorWindow
    {
        private const string MenuPath = "游戏框架/资源/资源管理器";
        private const string WindowTitle = "资源管理器";
        private const float RefreshButtonWidth = 50f;

        private Vector2 _listScroll;
        private int _selectedIndex = -1;
        private string _status = "就绪";

        protected override bool HasLeftPane => true;

        [MenuItem(MenuPath, false, 30)]
        public static void Open()
        {
            var window = GetWindow<ResourceDebugWindow>();
            window.titleContent = new GUIContent(WindowTitle);
            window.minSize = window.MinWindowSize;
        }

        protected override void DrawToolbar()
        {
            EditorToolbar.Draw(() =>
                {
                    if (EditorToolbar.Button("刷新", RefreshButtonWidth))
                        Repaint();
                },
                () =>
                {
                    if (Application.isPlaying && ResourceManager.TryGetInstance(out ResourceManager resourceManager))
                        GUILayout.Label($"已加载: {resourceManager.GetLoadedSnapshot().Count}", EditorStyles.miniLabel);
                });
        }

        protected override void DrawLeftPane()
        {
            if (!Application.isPlaying || !ResourceManager.TryGetInstance(out ResourceManager resourceManager))
            {
                EditorGUILayout.HelpBox("请进入 Play 模式且 ResourceManager 已初始化。", MessageType.Info);
                return;
            }

            var snapshot = resourceManager.GetLoadedSnapshot();
            _listScroll = EditorGUILayout.BeginScrollView(_listScroll, GUILayout.ExpandHeight(true));
            for (int i = 0; i < snapshot.Count; i++)
            {
                ResourceStats stats = snapshot[i];
                string label = $"{stats.Location} ({stats.RefCount})";
                if (GUILayout.Toggle(_selectedIndex == i, label, EditorStyles.toolbarButton))
                    _selectedIndex = i;
            }

            EditorGUILayout.EndScrollView();
        }

        protected override void DrawContent()
        {
            if (!Application.isPlaying)
            {
                _status = "请进入 Play 模式";
                EditorGUILayout.HelpBox("请进入 Play 模式后查看 ResourceManager 已加载资源。", MessageType.Info);
                return;
            }

            if (!ResourceManager.TryGetInstance(out ResourceManager resourceManager))
            {
                _status = "ResourceManager 未初始化";
                EditorGUILayout.HelpBox("ResourceManager 尚未初始化。", MessageType.Warning);
                return;
            }

            _status = "就绪";
            var snapshot = resourceManager.GetLoadedSnapshot();
            if (_selectedIndex < 0 || _selectedIndex >= snapshot.Count)
            {
                EditorGUILayout.HelpBox("从左栏选择一条资源记录。", MessageType.Info);
                return;
            }

            ResourceStats stats = snapshot[_selectedIndex];
            using (EditorPane.BeginBox())
            {
                EditorGUILayout.LabelField("Package", stats.PackageName);
                EditorGUILayout.LabelField("Location", stats.Location);
                EditorGUILayout.LabelField("RefCount", stats.RefCount.ToString());
                EditorGUILayout.LabelField("Asset Type", stats.AssetTypeName);
                EditorGUILayout.LabelField("Instance Count", stats.InstanceCount.ToString());
            }
        }

        protected override void DrawStatusBar()
        {
            EditorStatusBar.Draw(_status);
        }
    }
}
