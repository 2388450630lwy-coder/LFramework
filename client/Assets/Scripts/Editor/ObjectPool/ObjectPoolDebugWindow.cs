using Game.Core;
using Game.Editor.Common;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    public sealed class ObjectPoolDebugWindow : GameEditorWindow
    {
        private const string MenuPath = "游戏框架/对象池/对象池管理器";
        private const string WindowTitle = "对象池管理器";
        private const float SectionSpacing = 8f;
        private const float ListHeight = 180f;
        private const float RefreshButtonWidth = 50f;

        private Vector2 _poolScroll;
        private Vector2 _operationScroll;
        private bool _showPools = true;
        private bool _showOperationHistory = true;
        private string _status = "就绪";

        [MenuItem(MenuPath, false, 30)]
        public static void Open()
        {
            var window = GetWindow<ObjectPoolDebugWindow>();
            window.titleContent = new GUIContent(WindowTitle);
            window.minSize = window.MinWindowSize;
        }

        protected override void DrawToolbar()
        {
            if (!TryGetObjectPoolManager(out ObjectPoolManager objectPoolManager))
            {
                EditorToolbar.Draw(() =>
                    {
                        if (EditorToolbar.Button("刷新", RefreshButtonWidth))
                            Repaint();
                    });
                return;
            }

            EditorToolbar.Draw(() =>
                {
                    if (EditorToolbar.Button("刷新", RefreshButtonWidth))
                        Repaint();
                },
                () =>
                {
                    GUILayout.Label($"池数量: {objectPoolManager.PoolCount}", EditorStyles.miniLabel);
                    GUILayout.Label($"操作记录: {objectPoolManager.GetOperationHistory().Count}", EditorStyles.miniLabel);
                });
        }

        protected override void DrawContent()
        {
            if (!Application.isPlaying)
            {
                _status = "请进入 Play 模式";
                EditorGUILayout.HelpBox("请进入 Play 模式后查看 ObjectPoolManager 池状态与操作历史。", MessageType.Info);
                return;
            }

            if (!ObjectPoolManager.TryGetInstance(out ObjectPoolManager objectPoolManager))
            {
                _status = "ObjectPoolManager 未初始化";
                EditorGUILayout.HelpBox("ObjectPoolManager 尚未初始化。", MessageType.Warning);
                return;
            }

            _status = "就绪";
            DrawPools(objectPoolManager);
            EditorGUILayout.Space(SectionSpacing);
            DrawOperationHistory(objectPoolManager);
        }

        protected override void DrawStatusBar()
        {
            EditorStatusBar.Draw(_status);
        }

        private void DrawPools(ObjectPoolManager objectPoolManager)
        {
            _showPools = EditorGUILayout.Foldout(_showPools, "对象池列表", true);
            if (!_showPools)
                return;

            using (EditorPane.BeginBox(expandHeight: false))
            {
                _poolScroll = EditorGUILayout.BeginScrollView(_poolScroll, GUILayout.Height(ListHeight));
                var pools = objectPoolManager.GetPoolSnapshot();
                if (pools.Count == 0)
                {
                    EditorGUILayout.HelpBox("当前无对象池。", MessageType.Info);
                }
                else
                {
                    for (int i = 0; i < pools.Count; i++)
                    {
                        ObjectPoolStats stats = pools[i];
                        EditorGUILayout.LabelField($"{stats.Name}  |  {stats.ObjectTypeName}  |  容量={stats.Capacity}  |  空闲={stats.UnusedCount}  |  使用中={stats.InUseCount}  |  Get={stats.TotalGetCount}  |  Release={stats.TotalReleaseCount}");
                    }
                }

                EditorGUILayout.EndScrollView();
            }
        }

        private void DrawOperationHistory(ObjectPoolManager objectPoolManager)
        {
            _showOperationHistory = EditorGUILayout.Foldout(_showOperationHistory, "操作历史", true);
            if (!_showOperationHistory)
                return;

            using (EditorPane.BeginBox(expandHeight: false))
            {
                _operationScroll = EditorGUILayout.BeginScrollView(_operationScroll, GUILayout.Height(ListHeight));
                var history = objectPoolManager.GetOperationHistory();
                if (history.Count == 0)
                {
                    EditorGUILayout.HelpBox("暂无 Get / Release 记录。", MessageType.Info);
                }
                else
                {
                    for (int i = history.Count - 1; i >= 0; i--)
                    {
                        ObjectPoolOperationRecord record = history[i];
                        EditorGUILayout.LabelField($"t={record.Time:F2}s  {record.PoolName}  {record.Operation}");
                    }
                }

                EditorGUILayout.EndScrollView();
            }
        }

        private static bool TryGetObjectPoolManager(out ObjectPoolManager objectPoolManager)
        {
            objectPoolManager = null;
            if (!Application.isPlaying)
                return false;

            return ObjectPoolManager.TryGetInstance(out objectPoolManager);
        }

        private void Update()
        {
            if (Application.isPlaying)
                Repaint();
        }
    }
}
