using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Debugger
{
    public sealed class UIInformationWindow : DebuggerWindowBase
    {
        private readonly List<(string Label, string Value)> _rows = new();
        private float _nextRefresh;

        protected override void OnEnter()
        {
            _nextRefresh = 0f;
        }

        protected override void OnDrawScrollableWindow()
        {
            UIManager manager = UIManager.Instance;
            if (manager == null || !manager.IsReady)
            {
                GUILayout.Label("UIManager is not ready.");
                return;
            }

            // 一轮 IMGUI 布局和重绘使用同一份快照。
            if (Event.current.type == EventType.Layout && Time.unscaledTime >= _nextRefresh)
            {
                _rows.Clear();
                manager.CollectDebugRows(_rows);
                _nextRefresh = Time.unscaledTime + 0.5f;
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Refresh"))
                _nextRefresh = 0f;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (GUILayout.Button("Back"))
                manager.Back();
            if (GUILayout.Button("Close stack"))
                manager.CloseAll();
            if (GUILayout.Button("Clear idle pool"))
                manager.ClearIdlePool();
#endif
            GUILayout.EndHorizontal();

            GUILayout.BeginVertical("box");
            foreach (var (label, value) in _rows)
            {
                if (value == null)
                    GUILayout.Label($"<b>{label}</b>");
                else
                    DrawItem(label, value);
            }
            GUILayout.EndVertical();
        }
    }
}
