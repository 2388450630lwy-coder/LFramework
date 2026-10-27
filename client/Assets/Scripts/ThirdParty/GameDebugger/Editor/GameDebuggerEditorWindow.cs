using Debugger;
using UnityEditor;
using UnityEngine;

namespace Debugger.Editor
{
    /// <summary>
    /// 编辑模式下通过 <b>Ctrl+G</b> 打开的 Game Debugger 面板（与运行时使用同一套 <see cref="DebuggerManager"/> 页签）。
    /// </summary>
    public sealed class GameDebuggerEditorWindow : EditorWindow
    {
        const string MenuPath = "游戏框架/调试器 %g";

        DebuggerManager _manager;
        double          _lastEditorTime;

        // 编辑器 GUISkin 默认 label/toggle 的 richText 为 false，<color>、<b> 不生效
        static GUIStyle _stRichLabel;
        static GUIStyle _stRichToggle;

        [MenuItem(MenuPath, false, 0)]
        public static void Open()
        {
            var win = GetWindow<GameDebuggerEditorWindow>();
            win.titleContent  = new GUIContent("游戏调试器");
            win.minSize       = new Vector2(480f, 360f);
        }

        void OnEnable()
        {
            if (_manager == null)
                _manager = new DebuggerManager();
            _lastEditorTime = EditorApplication.timeSinceStartup;
            DebuggerRootGui.NotifyEnter(_manager.DebuggerWindowRoot);
        }

        void OnDisable()
        {
            if (_manager != null)
            {
                DebuggerRootGui.NotifyLeave(_manager.DebuggerWindowRoot);
                _manager.Dispose();
                _manager = null;
            }
        }

        void Update()
        {
            if (_manager == null) return;
            double t  = EditorApplication.timeSinceStartup;
            float  dt = Mathf.Clamp((float)(t - _lastEditorTime), 0.0001f, 0.1f);
            _lastEditorTime = t;
            _manager.DebuggerWindowRoot.Update(dt, dt);
        }

        void OnGUI()
        {
            if (_manager == null) return;

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox(
                    "编辑模式：可浏览页签。Hierarchy / 场景类信息与运行中一致时请在 Play 下使用；\n" +
                    "仅运行时的 WhosyourDaddy 存在时，\"Other/Settings\" 中窗口布局才生效。",
                    MessageType.Info);
            }

            // 与 Game 视图不同，Editor 的 IMGUI 默认不解析富文本，需为常用控件开启 richText
            GUIStyle prevLabel  = GUI.skin.label;
            GUIStyle prevToggle = GUI.skin.toggle;
            if (_stRichLabel == null)
            {
                _stRichLabel  = new GUIStyle(prevLabel)  { richText = true, wordWrap = true };
                _stRichToggle = new GUIStyle(prevToggle) { richText = true, wordWrap = true };
            }
            GUI.skin.label  = _stRichLabel;
            GUI.skin.toggle = _stRichToggle;
            try
            {
                DebuggerRootGui.DrawRootContent(_manager);
            }
            finally
            {
                GUI.skin.label  = prevLabel;
                GUI.skin.toggle = prevToggle;
            }
        }
    }
}
