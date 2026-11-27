using UnityEngine;
using UnityEngine.InputSystem;

namespace Debugger
{
    public partial class WhosyourDaddy : MonoBehaviour
    {
        private static WhosyourDaddy _instance;
        public static WhosyourDaddy Instance => _instance;

        // 设计基准分辨率（与 DefaultWindowRect 一样按当前 Screen 横竖屏取值）
        private float DesignWidth => Screen.width < Screen.height ? 1080f : 1920f;
        private float DesignHeight => Screen.width < Screen.height ? 1920f : 1080f;

        // _scaleFactor 在 OnGUI 中每帧根据实际分辨率动态计算，不再硬编码
        private float _scaleFactor = 1f;
        //默认调试器漂浮框大小（设计空间坐标），贴在右上角
        private Rect DefaultIconRect
        {
            get
            {
                float scaleFactor = Mathf.Min(Screen.width / DesignWidth, Screen.height / DesignHeight);
                float totalScale = scaleFactor * _defaultWindowScale;
                return new Rect(Screen.width / totalScale - 150f, 10f, 120f, 60f);
            }
        }
        //默认调试器窗口大小（设计空间坐标），横屏/竖屏自适应
        private Rect DefaultWindowRect => Screen.width < Screen.height
            ? new Rect(10f, 10f, 500f, 700f)
            : new Rect(10f, 10f, 700f, 500f);
        private float _defaultWindowScale = 2f;

        private DebuggerManager _debuggerManager;
        private Rect _dragRect = new(0f, 0f, float.MaxValue, 25f);
        private bool _showFullWindow;
        private Rect _iconRect;
   
        private Rect _windowRect;
        
        private float _windowScale;

        [SerializeField]
        private GUISkin _skin = null;

        [SerializeField]
        private DebuggerActiveWindowType _activeWindowType = DebuggerActiveWindowType.AlwaysOpen;
        private FpsCounter _fpsCounter;

        private GameMasterCtrl _gameMasterCtrl;
        private GUIStyle _bigFontStyle;

        [SerializeField]
        private bool _activeWindow = false;

        public float WindowScale
        {
            get => _windowScale;
            set => _windowScale = value;
        }

        public Rect IconRect
        {
            get => _iconRect;
            set => _iconRect = value;
        }

        public Rect WindowRect
        {
            get => _windowRect;
            set => _windowRect = value;
        }
   

        // 当前帧的分辨率缩放比（供其他窗口读取）
        public float ScaleFactor => _scaleFactor;

        private void Awake()
        {
            if (_instance != null)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _fpsCounter = new FpsCounter(2f);
            _gameMasterCtrl = new GameMasterCtrl();
            _debuggerManager = new DebuggerManager();

            UpdateWindowsRect();
            ChangeWindowType();

            DebuggerRootGui.NotifyEnter(_debuggerManager.DebuggerWindowRoot);
#endif
        }

        private void UpdateWindowsRect()
        {
            _iconRect = DefaultIconRect;
            _windowRect = DefaultWindowRect;
            _windowScale = _defaultWindowScale;
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _debuggerManager?.DebuggerWindowRoot.Update(Time.deltaTime, Time.unscaledDeltaTime);
            _fpsCounter?.Update(Time.deltaTime, Time.unscaledDeltaTime);
            _gameMasterCtrl?.Update();

            if (Keyboard.current != null && Keyboard.current.backquoteKey.wasPressedThisFrame)
                _showFullWindow = !_showFullWindow;
#endif
        }

        private void OnGUI()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_activeWindow == false)
                return;

            GUISkin cachedGuiSkin = GUI.skin;
            Matrix4x4 cachedMatrix = GUI.matrix;
            GUI.skin = _skin;

            // 根据实际分辨率与设计分辨率的比值动态计算缩放
            _scaleFactor = Mathf.Min(Screen.width / DesignWidth, Screen.height / DesignHeight);
            float totalScale = _scaleFactor * _windowScale;
            if (!(totalScale > 0f))
            {
                GUI.skin = cachedGuiSkin;
                return;
            }

            GUI.matrix = Matrix4x4.Scale(new Vector3(totalScale, totalScale, 1f));

            if (_showFullWindow)
                _windowRect = GUILayout.Window(0, _windowRect, DrawWindow, "<b>LFRAMEWORK DEBUGGER</b>");
            else
                _iconRect = GUILayout.Window(0, _iconRect, DrawDebuggerWindowIcon, "<b>DEBUGGER</b>");

            GUI.matrix = cachedMatrix;
            GUI.skin = cachedGuiSkin;
#endif
        }

        private void OnDestroy()
        {
            if (_instance != this)
                return;

            _instance = null;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_debuggerManager != null)
            {
                DebuggerRootGui.NotifyLeave(_debuggerManager.DebuggerWindowRoot);
                _debuggerManager.Dispose();
                _debuggerManager = null;
            }

            _gameMasterCtrl?.OnDispose();
            _gameMasterCtrl = null;

            _fpsCounter?.OnDispose();
            _fpsCounter = null;
#endif
        }

        private void ChangeWindowType()
        {
            switch (_activeWindowType)
            {
                case DebuggerActiveWindowType.AlwaysOpen:
                    _activeWindow = true;
                    break;
                case DebuggerActiveWindowType.OnlyOpenWhenDevelopment:
                    _activeWindow = Debug.isDebugBuild;
                    break;
                case DebuggerActiveWindowType.OnlyOpenInEditor:
                    _activeWindow = Application.isEditor;
                    break;
                default:
                    _activeWindow = false;
                    break;
            }
        }

        private void DrawWindow(int windowId)
        {
            GUI.DragWindow(_dragRect);
            DebuggerRootGui.DrawRootContent(_debuggerManager, () => _showFullWindow = false);
        }

        private void DrawDebuggerWindowIcon(int windowId)
        {
            GUI.DragWindow(_dragRect);
            GUILayout.Space(5);
            Color32 color = Color.white;
            string title = string.Format("<color=#{0}{1}{2}{3}><b>FPS: {4}</b></color>", color.r.ToString("x2"), color.g.ToString("x2"), color.b.ToString("x2"), color.a.ToString("x2"), _fpsCounter.CurrentFps.ToString("F2"));
            
            _bigFontStyle ??= new GUIStyle(GUI.skin.button);
            _bigFontStyle.fontSize = 14; // 设计空间字号，GUI.matrix 统一缩放
            if (GUILayout.Button(title, _bigFontStyle, GUILayout.Width(120f), GUILayout.Height(50f)))
                _showFullWindow = true;       
        }

        public void CopyToClipboard(string context)
        {
            GUIUtility.systemCopyBuffer = context;
        }

        public void ResetLayout()
        {
            _iconRect = DefaultIconRect;
            _windowRect = DefaultWindowRect;
            _windowScale = _defaultWindowScale;
        }

        // 将屏幕像素坐标换算为当前设计空间坐标（供外部使用）
        public Vector2 ScreenToDesign(Vector2 screenPos)
        {
            float totalScale = _scaleFactor * _windowScale;
            return totalScale > 0f ? screenPos / totalScale : screenPos;
        }
    }
}

