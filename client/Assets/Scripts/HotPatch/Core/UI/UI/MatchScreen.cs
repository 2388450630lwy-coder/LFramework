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
            bool hasModeChanged = Mode != _appliedMode;
            bool hasScreenChanged = Screen.width != _lastScreenWidth || Screen.height != _lastScreenHeight
                || Screen.safeArea != _lastSafeArea;

            if (!hasModeChanged && !hasScreenChanged)
                return;

            if (hasScreenChanged)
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
            if (_screenWidth <= 0f || _screenHeight <= 0f)
                return;

            Rect safeArea = Screen.safeArea;
            float offsetLeft = safeArea.x * _screenScale;
            float offsetRight = (_screenWidth - safeArea.xMax) * _screenScale;
            float offsetBottom = 0f;
            // float offsetBottom = safeArea.y * _screenScale;
            float offsetTop = (_screenHeight - safeArea.yMax) * _screenScale;
            if (offsetLeft <= 0f && offsetRight <= 0f && offsetBottom <= 0f && offsetTop <= 0f)
                return;

#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
            return;
#endif

            if (_appliedMode == StretchMode.FullScreen)
            {
                _rectTransform.anchorMin = Vector2.zero;
                _rectTransform.anchorMax = Vector2.one;
                _rectTransform.SetLeft(offsetLeft);
                _rectTransform.SetRight(offsetRight);
                _rectTransform.SetBottom(offsetBottom);
                _rectTransform.SetTop(offsetTop);
            }
            else if (_appliedMode == StretchMode.VerticalLeft)
            {
                Vector2 pos = _localPosition;
                pos.x += offsetLeft;
                _rectTransform.anchoredPosition = pos;
            }
            else if (_appliedMode == StretchMode.VerticalRight)
            {
                Vector2 pos = _localPosition;
                pos.x -= offsetRight;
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
