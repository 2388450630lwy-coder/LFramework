using System;
using Game.Core;
using UnityEngine;

namespace Game.Core.UI.View
{
    public enum StretchMode
    {
        None,
        FullScreen,
        VerticalLeft,
        VerticalRight,
    }

    [RequireComponent(typeof(RectTransform))]
    [ExecuteInEditMode]
    public class MatchScreen : MonoBehaviour
    {
        private const float DefaultAspectRatio = 1.77778f;

        private static float _screenScale;
        private static float _screenWidth;
        private static float _screenHeight;

        private RectTransform _rectTransform;
        private Vector2 _localPosition;
        private StretchMode _appliedMode = StretchMode.None;
        private int _lastScreenWidth;
        private int _lastScreenHeight;
        private Rect _lastSafeArea;

        public float AspectRatio = DefaultAspectRatio;

        public StretchMode Mode = StretchMode.None;

        public event Action OnConvertScreen;

        private void Awake()
        {
            InitScreen();
            CacheRectTransform();
            SyncScreenSnapshot();
        }

        private void OnEnable()
        {
            ConvertScreen(Mode);
        }

        private void Update()
        {
            bool modeChanged = Mode != _appliedMode;
            bool screenChanged = Screen.width != _lastScreenWidth || Screen.height != _lastScreenHeight
                || Screen.safeArea != _lastSafeArea;

            if (!modeChanged && !screenChanged)
                return;

            if (screenChanged)
            {
                InitScreen();
                SyncScreenSnapshot();
            }

            ConvertScreen(Mode);
        }

        public static void InitScreen()
        {
            RectTransform uiRootRect = UILayers.Instance.RootUiLayer;
            if (uiRootRect == null)
                return;

            _screenWidth = Screen.width;
            _screenHeight = Screen.height;
            _screenScale = uiRootRect.rect.width / _screenWidth;
        }

        public void ConvertScreen(StretchMode mode)
        {
            if (_rectTransform == null)
                CacheRectTransform();

            Mode = mode;
            _appliedMode = mode;

            // 依赖：适配控件与父节点宽高对齐，且父节点与屏幕对齐。
            Rect safeArea = Screen.safeArea;
            float safeScreenWidth = safeArea.x + safeArea.width;
            float deltaX = _screenWidth - safeScreenWidth;
            if (deltaX <= 0 && safeArea.x <= 0)
                return;

#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
            return;
#endif

            float offsetHorizontal = Mathf.Max(safeArea.x, deltaX) * _screenScale;

            if (_appliedMode == StretchMode.FullScreen)
            {
                _rectTransform.anchorMin = Vector2.zero;
                _rectTransform.anchorMax = Vector2.one;
                _rectTransform.SetHorizontal(offsetHorizontal);
            }
            else if (_appliedMode == StretchMode.VerticalLeft)
            {
                Vector2 pos = _localPosition;
                pos.x += offsetHorizontal;
                _rectTransform.anchoredPosition = pos;
            }
            else if (_appliedMode == StretchMode.VerticalRight)
            {
                Vector2 pos = _localPosition;
                pos.x -= offsetHorizontal;
                _rectTransform.anchoredPosition = pos;
            }

            OnConvertScreen?.Invoke();
        }

        private void CacheRectTransform()
        {
            _rectTransform = GetComponent<RectTransform>();
            _localPosition = _rectTransform.anchoredPosition;
        }

        private void SyncScreenSnapshot()
        {
            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;
            _lastSafeArea = Screen.safeArea;
        }
    }
}
