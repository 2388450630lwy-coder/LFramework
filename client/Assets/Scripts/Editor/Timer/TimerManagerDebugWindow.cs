using Game.Core;
using Game.Editor.Common;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    public sealed class TimerManagerDebugWindow : GameEditorWindow
    {
        private const string MenuPath = "游戏框架/定时器/定时器管理器";
        private const string WindowTitle = "定时器管理器";
        private const float ListHeight = 280f;
        private const float RefreshButtonWidth = 50f;

        private Vector2 _timerScroll;
        private bool _showActiveTimers = true;
        private string _status = "就绪";

        [MenuItem(MenuPath, false, 25)]
        public static void Open()
        {
            var window = GetWindow<TimerManagerDebugWindow>();
            window.titleContent = new GUIContent(WindowTitle);
            window.minSize = window.MinWindowSize;
        }

        protected override void DrawToolbar()
        {
            if (!TryGetTimerManager(out TimerManager timerManager))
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
                    GUILayout.Label($"活跃定时器: {timerManager.ActiveTimerCount}", EditorStyles.miniLabel);
                });
        }

        protected override void DrawContent()
        {
            if (!Application.isPlaying)
            {
                _status = "请进入 Play 模式";
                EditorGUILayout.HelpBox("请进入 Play 模式后查看 TimerManager 活跃定时器。", MessageType.Info);
                return;
            }

            if (!TimerManager.TryGetInstance(out TimerManager timerManager))
            {
                _status = "TimerManager 未初始化";
                EditorGUILayout.HelpBox("TimerManager 尚未初始化。", MessageType.Warning);
                return;
            }

            _status = "就绪";
            DrawActiveTimers(timerManager);
        }

        protected override void DrawStatusBar()
        {
            EditorStatusBar.Draw(_status);
        }

        private void DrawActiveTimers(TimerManager timerManager)
        {
            _showActiveTimers = EditorGUILayout.Foldout(_showActiveTimers, "活跃定时器", true);
            if (!_showActiveTimers)
                return;

            using (EditorPane.BeginBox(expandHeight: false))
            {
                _timerScroll = EditorGUILayout.BeginScrollView(_timerScroll, GUILayout.Height(ListHeight));
                var timers = timerManager.GetTimerSnapshot();
                if (timers.Count == 0)
                {
                    EditorGUILayout.HelpBox("当前无活跃定时器。", MessageType.Info);
                }
                else
                {
                    for (int i = 0; i < timers.Count; i++)
                        EditorGUILayout.LabelField(FormatTimerLine(timers[i]));
                }

                EditorGUILayout.EndScrollView();
            }
        }

        private static string FormatTimerLine(TimerInfo info)
        {
            string remainingText = info.IsFrameBased
                ? $"剩余={info.RemainingFrames}帧"
                : info.ModeName == "Loop"
                    ? $"剩余={info.RemainingTime:F2}s / {info.Interval:F2}s  次数={FormatLoopCount(info.RemainingLoops)}"
                    : $"剩余={info.RemainingTime:F2}s";

            string timeScaleText = info.IsFrameBased || !info.UseUnscaledTime ? string.Empty : "  Unscaled";
            string pausedText = info.IsPaused ? "  [暂停]" : string.Empty;

            return $"#{info.Id}  {info.ModeName}  |  {info.CallbackName}  |  Owner={info.OwnerName}  |  {remainingText}{timeScaleText}{pausedText}";
        }

        private static string FormatLoopCount(int remainingLoops)
        {
            return remainingLoops < 0 ? "∞" : remainingLoops.ToString();
        }

        private static bool TryGetTimerManager(out TimerManager timerManager)
        {
            timerManager = null;
            if (!Application.isPlaying)
                return false;

            return TimerManager.TryGetInstance(out timerManager);
        }

        private void Update()
        {
            if (Application.isPlaying)
                Repaint();
        }
    }
}
