using Game.Core;
using Game.Editor.Common;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    public sealed class EventManagerDebugWindow : GameEditorWindow
    {
        private const string MenuPath = "游戏框架/事件/事件管理器";
        private const string WindowTitle = "事件管理器";
        private const float SectionSpacing = 8f;
        private const float ListHeight = 180f;
        private const float RefreshButtonWidth = 50f;

        private Vector2 _subscriptionScroll;
        private Vector2 _broadcastScroll;
        private bool _showSubscriptions = true;
        private bool _showBroadcastHistory = true;
        private string _status = "就绪";

        [MenuItem(MenuPath, false, 20)]
        public static void Open()
        {
            var window = GetWindow<EventManagerDebugWindow>();
            window.titleContent = new GUIContent(WindowTitle);
            window.minSize = window.MinWindowSize;
        }

        protected override void DrawToolbar()
        {
            if (!TryGetEventManager(out EventManager eventManager))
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
                    GUILayout.Label($"订阅数: {eventManager.GetSubscriptionSnapshot().Count}", EditorStyles.miniLabel);
                    GUILayout.Label($"广播数: {eventManager.GetBroadcastHistory().Count}", EditorStyles.miniLabel);
                });
        }

        protected override void DrawContent()
        {
            if (!Application.isPlaying)
            {
                _status = "请进入 Play 模式";
                EditorGUILayout.HelpBox("请进入 Play 模式后查看 EventManager 订阅与广播历史。", MessageType.Info);
                return;
            }

            if (!EventManager.TryGetInstance(out EventManager eventManager))
            {
                _status = "EventManager 未初始化";
                EditorGUILayout.HelpBox("EventManager 尚未初始化。", MessageType.Warning);
                return;
            }

            _status = "就绪";
            DrawSubscriptions(eventManager);
            EditorGUILayout.Space(SectionSpacing);
            DrawBroadcastHistory(eventManager);
        }

        protected override void DrawStatusBar()
        {
            EditorStatusBar.Draw(_status);
        }

        private void DrawSubscriptions(EventManager eventManager)
        {
            _showSubscriptions = EditorGUILayout.Foldout(_showSubscriptions, "订阅列表", true);
            if (!_showSubscriptions)
                return;

            using (EditorPane.BeginBox(expandHeight: false))
            {
                _subscriptionScroll = EditorGUILayout.BeginScrollView(_subscriptionScroll,
                    GUILayout.Height(ListHeight));
                var subscriptions = eventManager.GetSubscriptionSnapshot();
                if (subscriptions.Count == 0)
                {
                    EditorGUILayout.HelpBox("当前无订阅。", MessageType.Info);
                }
                else
                {
                    for (int i = 0; i < subscriptions.Count; i++)
                    {
                        EventSubscriptionInfo info = subscriptions[i];
                        string ownerText = string.IsNullOrEmpty(info.OwnerName) ? "-" : info.OwnerName;
                        EditorGUILayout.LabelField(
                            $"{info.EventName}  |  {info.HandlerName}  |  Owner={ownerText}  |  优先级={info.Priority}");
                    }
                }

                EditorGUILayout.EndScrollView();
            }
        }

        private void DrawBroadcastHistory(EventManager eventManager)
        {
            _showBroadcastHistory = EditorGUILayout.Foldout(_showBroadcastHistory, "广播历史", true);
            if (!_showBroadcastHistory)
                return;

            using (EditorPane.BeginBox(expandHeight: false))
            {
                _broadcastScroll = EditorGUILayout.BeginScrollView(_broadcastScroll, GUILayout.Height(ListHeight));
                var history = eventManager.GetBroadcastHistory();
                if (history.Count == 0)
                {
                    EditorGUILayout.HelpBox("暂无广播记录。", MessageType.Info);
                }
                else
                {
                    for (int i = history.Count - 1; i >= 0; i--)
                    {
                        EventBroadcastRecord record = history[i];
                        EditorGUILayout.LabelField($"t={record.Time:F2}s  {record.EventName}  订阅者={record.SubscriberCount}  {record.DurationMs:F3}ms");
                    }
                }

                EditorGUILayout.EndScrollView();
            }
        }

        private static bool TryGetEventManager(out EventManager eventManager)
        {
            eventManager = null;
            if (!Application.isPlaying)
                return false;

            return EventManager.TryGetInstance(out eventManager);
        }

        private void Update()
        {
            if (Application.isPlaying)
                Repaint();
        }
    }
}
