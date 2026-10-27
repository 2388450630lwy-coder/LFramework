using UnityEngine;
using Game.Logger;

namespace Debugger
{
    public class GMWindow : DebuggerWindowBase
    {
        private string _inputText = string.Empty;
        private GMSubWindowBase _subWindow;
        protected override void OnDrawScrollableWindow()
        {
            if (_subWindow != null)
            {
                if (GUILayout.Button("返回"))
                {
                    _subWindow?.OnRelease();
                    _subWindow = null;
                }
                _subWindow?.Show();
                return;
            }

            if (GUILayout.Button("GameSettingWindow")) 
            {
                ShowSubWindow<GameSettingWindow>();
            }
            GUILayout.BeginHorizontal();
            _inputText = GUILayout.TextField(_inputText);
            if (GUILayout.Button("发送", GUILayout.Width(100)))
            {
                GameLogger.Log("Send");
            }
            GUILayout.EndHorizontal();
        }

        private void ShowSubWindow<T>() where T : GMSubWindowBase, new()
        {
            T window = new T();
            window.OnInit();
            _subWindow = window;
        }
    }
}