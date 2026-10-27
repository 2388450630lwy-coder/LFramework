using UnityEngine;

namespace Debugger
{
    public class DebuggerWindowBase : IDebuggerWindow
    {
        private bool _isInit = false;
        private static float TitleWidth => Screen.width < Screen.height ? 160f : 240f;
        public string Name { get; private set; }
        private Vector2 _scollPostition = Vector2.zero;

        public void Init()
        {
            OnInit();
            _isInit = true;
        }


        public void Enter()
        {
            OnEnter();
        }

        public void Update(float elapseSeconds, float realElapseSeconds)
        {
            OnUpdate(elapseSeconds, realElapseSeconds);
        }

        public virtual void Draw()
        {
            if (!_isInit)
                return;

            _scollPostition = GUILayout.BeginScrollView(_scollPostition);
            {
                OnDrawScrollableWindow();
            }
            GUILayout.EndScrollView();
        }

        public void Leave()
        {
            OnLeave();
        }


        public void Dispose()
        {
            OnDispose();
            _isInit = false;
        }

        protected static void DrawItem(string title, string content)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(title, GUILayout.Width(TitleWidth));

            if (GUILayout.Button(content, "label"))
            {
                DebuggerClipboard.Copy(content);
            }
            
            GUILayout.EndHorizontal();
        }

        protected virtual void OnInit() {}
        protected virtual void OnEnter() {}
        protected virtual void OnDrawScrollableWindow() {}
        protected virtual void OnUpdate(float elapseSeconds, float realElapseSeconds) {}
        protected virtual void OnLeave() {}
        protected virtual void OnDispose() {}
        protected static string GetByteLengthString(long byteLength)
        {
            if (byteLength < 1024L) // 2 ^ 10
            {
                return $"{byteLength.ToString()} Bytes";
            }

            if (byteLength < 1048576L) // 2 ^ 20
            {
                return $"{(byteLength / 1024f):F2} KB";
            }

            if (byteLength < 1073741824L) // 2 ^ 30
            {
                return $"{(byteLength / 1048576f):F2} MB";
            }

            if (byteLength < 1099511627776L) // 2 ^ 40
            {
                return $"{(byteLength / 1073741824f):F2} GB";
            }

            if (byteLength < 1125899906842624L) // 2 ^ 50
            {
                return $"{(byteLength / 1099511627776f):F2} TB";
            }

            if (byteLength < 1152921504606846976L) // 2 ^ 60
            {
                return $"{(byteLength / 1125899906842624f):F2} PB";
            }

            return $"{(byteLength / 1152921504606846976f):F2} EB";
        }

    }
}