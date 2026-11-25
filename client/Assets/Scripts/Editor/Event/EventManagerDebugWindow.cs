using System.Collections.Generic;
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
        private const int MaxBroadcastHistoryCount = 128;
        private const double RefreshIntervalSeconds = 0.25d;

        private readonly List<EventSubscriptionInfo> _subscriptions = new();
        private readonly Queue<BroadcastRecord> _broadcastHistory = new(MaxBroadcastHistoryCount);
        private readonly List<BroadcastRecord> _visibleBroadcastHistory = new(MaxBroadcastHistoryCount);
        private double _nextRefreshTime;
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

        protected override void OnEnable()
        {
            base.OnEnable();
            EventManager.BroadcastRecorded += OnBroadcastRecorded;
            Refresh();
        }

        private void OnDisable()
        {
            EventManager.BroadcastRecorded -= OnBroadcastRecorded;
            _broadcastHistory.Clear();
            _visibleBroadcastHistory.Clear();
            _subscriptions.Clear();
        }

        protected override void DrawToolbar()
        {
            EditorToolbar.Draw(() =>
                {
                    if (EditorToolbar.Button("刷新", RefreshButtonWidth))
                        Refresh();
                },
                () =>
                {
                    if (!Application.isPlaying || EventManager.Instance == null)
                        return;

                    GUILayout.Label($"订阅数: {_subscriptions.Count}", EditorStyles.miniLabel);
                    GUILayout.Label($"广播数: {_visibleBroadcastHistory.Count}", EditorStyles.miniLabel);
                });
        }

        protected override void DrawContent()
        {
            if (!Application.isPlaying)
            {
                _broadcastHistory.Clear();
                _visibleBroadcastHistory.Clear();
                _subscriptions.Clear();
                _status = "请进入 Play 模式";
                EditorGUILayout.HelpBox("请进入 Play 模式后查看 EventManager 订阅与广播历史。", MessageType.Info);
                return;
            }

            if (EventManager.Instance == null)
            {
                _status = "EventManager 未初始化";
                EditorGUILayout.HelpBox("EventManager 尚未初始化。", MessageType.Warning);
                return;
            }

            _status = "就绪";
            DrawSubscriptions();
            EditorGUILayout.Space(SectionSpacing);
            DrawBroadcastHistory();
        }

        protected override void DrawStatusBar()
        {
            EditorStatusBar.Draw(_status);
        }

        private void DrawSubscriptions()
        {
            _showSubscriptions = EditorGUILayout.Foldout(_showSubscriptions, "订阅列表", true);
            if (!_showSubscriptions)
                return;

            using (EditorPane.BeginBox(expandHeight: false))
            {
                _subscriptionScroll = EditorGUILayout.BeginScrollView(_subscriptionScroll, GUILayout.Height(ListHeight));
                if (_subscriptions.Count == 0)
                {
                    EditorGUILayout.HelpBox("当前无订阅。", MessageType.Info);
                }
                else
                {
                    for (int i = 0; i < _subscriptions.Count; i++)
                    {
                        EventSubscriptionInfo info = _subscriptions[i];
                        string ownerText = string.IsNullOrEmpty(info.OwnerName) ? "-" : info.OwnerName;
                        EditorGUILayout.LabelField(
                            $"{info.EventName}  |  {info.HandlerName}  |  Owner={ownerText}  |  优先级={info.Priority}");
                    }
                }

                EditorGUILayout.EndScrollView();
            }
        }

        private void DrawBroadcastHistory()
        {
            _showBroadcastHistory = EditorGUILayout.Foldout(_showBroadcastHistory, "广播历史", true);
            if (!_showBroadcastHistory)
                return;

            using (EditorPane.BeginBox(expandHeight: false))
            {
                _broadcastScroll = EditorGUILayout.BeginScrollView(_broadcastScroll, GUILayout.Height(ListHeight));
                if (_visibleBroadcastHistory.Count == 0)
                {
                    EditorGUILayout.HelpBox("暂无广播记录。", MessageType.Info);
                }
                else
                {
                    for (int i = _visibleBroadcastHistory.Count - 1; i >= 0; i--)
                    {
                        BroadcastRecord record = _visibleBroadcastHistory[i];
                        EditorGUILayout.LabelField(
                            $"t={record.Time:F2}s  {record.EventName}  成功回调数={record.SuccessfulHandlerCount}  " +
                            $"{record.DurationMs:F3}ms");
                    }
                }

                EditorGUILayout.EndScrollView();
            }
        }

        private void Update()
        {
            if (Application.isPlaying && EditorApplication.timeSinceStartup >= _nextRefreshTime)
                Refresh();
        }

        private void Refresh()
        {
            _nextRefreshTime = EditorApplication.timeSinceStartup + RefreshIntervalSeconds;
            _visibleBroadcastHistory.Clear();
            EventManager eventManager = EventManager.Instance;
            if (Application.isPlaying && eventManager != null)
            {
                eventManager.CollectSubscriptions(_subscriptions);
                foreach (BroadcastRecord record in _broadcastHistory)
                    _visibleBroadcastHistory.Add(record);
            }
            else
            {
                _subscriptions.Clear();
            }

            Repaint();
        }

        private void OnBroadcastRecorded(string eventName, int successfulHandlerCount, double durationMs)
        {
            if (_broadcastHistory.Count == MaxBroadcastHistoryCount)
                _broadcastHistory.Dequeue();

            _broadcastHistory.Enqueue(new BroadcastRecord
            {
                EventName = eventName,
                Time = Time.realtimeSinceStartup,
                SuccessfulHandlerCount = successfulHandlerCount,
                DurationMs = durationMs,
            });
        }

        private struct BroadcastRecord
        {
            public string EventName;
            public float Time;
            public int SuccessfulHandlerCount;
            public double DurationMs;
        }
    }
}
