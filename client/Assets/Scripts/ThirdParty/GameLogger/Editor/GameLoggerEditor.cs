using System;
using Game.Editor.Common;
using Game.Logger;
using UnityEditor;
using UnityEngine;

namespace Game.Logger.Editor
{
    public sealed class GameLoggerEditor : GameEditorWindow
    {
        private const string MenuPath = "游戏框架/日志/日志窗口";
        private const string WindowTitle = "日志窗口";
        private const float ActionButtonWidth = 70f;

        [SerializeField]
        private Channel _loggerChannels = GameLogger.AllChannels;

        [MenuItem(MenuPath)]
        public static void ShowWindow()
        {
            var window = GetWindow<GameLoggerEditor>();
            window.titleContent = new GUIContent(WindowTitle);
            window.minSize = window.MinWindowSize;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            titleContent = new GUIContent(WindowTitle);
            GameLogger.SetChannels(_loggerChannels);
        }

        protected override void DrawToolbar()
        {
            EditorToolbar.Draw(
                () =>
                {
                    if (EditorToolbar.Button("全部清除", ActionButtonWidth))
                    {
                        _loggerChannels = 0;
                        ApplyChannelsIfPlaying();
                    }

                    if (EditorToolbar.Button("全部选中", ActionButtonWidth))
                    {
                        _loggerChannels = GameLogger.AllChannels;
                        ApplyChannelsIfPlaying();
                    }
                });
        }

        protected override void DrawContent()
        {
            EditorPane.DrawHeader("日志通道");
            EditorGUILayout.HelpBox(GetPlayHint(), MessageType.Info);

            using (EditorPane.BeginBox())
            {
                EditorGUI.BeginChangeCheck();
                DrawChannelToggles();
                if (EditorGUI.EndChangeCheck())
                    ApplyChannelsIfPlaying();
            }
        }

        protected override void DrawStatusBar()
        {
            string status = Application.isPlaying ? "就绪" : "未进入 Play";
            EditorStatusBar.Draw(status, extra: $"已启用 {CountEnabledChannels()} 个通道");
        }

        private void DrawChannelToggles()
        {
            foreach (Channel channel in Enum.GetValues(typeof(Channel)))
            {
                bool enabled = (_loggerChannels & channel) == channel;
                bool next = EditorGUILayout.ToggleLeft(GetChannelLabel(channel), enabled);
                if (next == enabled)
                    continue;

                _loggerChannels ^= channel;
            }
        }

        private void ApplyChannelsIfPlaying()
        {
            if (!EditorApplication.isPlaying)
                return;

            GameLogger.SetChannels(_loggerChannels);
        }

        private int CountEnabledChannels()
        {
            int count = 0;
            foreach (Channel channel in Enum.GetValues(typeof(Channel)))
            {
                if ((_loggerChannels & channel) == channel)
                    count++;
            }

            return count;
        }

        private static string GetPlayHint()
        {
            if (Application.isPlaying)
                return "点击通道切换是否输出。Play 模式下立即生效。";

            return "先勾选通道，进入 Play 后生效。也可在 Play 中切换。";
        }

        private static string GetChannelLabel(Channel channel)
        {
            switch (channel)
            {
                case Channel.Default:
                    return "Default（默认）";
                case Channel.Patch:
                    return "Patch（热更）";
                case Channel.Resource:
                    return "Resource（资源）";
                case Channel.NetWork:
                    return "NetWork（网络）";
                case Channel.UI:
                    return "UI";
                case Channel.Localization:
                    return "Localisation（本地化）";
                case Channel.Audio:
                    return "Audio（音频）";
                default:
                    return channel.ToString();
            }
        }
    }
}
