using System;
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
        private static float _screenScale;
        private static float _screenWidth;
        private static float _screenHeight;

        private RectTransform _rectTransform;
        private Vector2 _anchorMin;
        private Vector2 _anchorMax;
        private Vector2 _offsetMin;
        private Vector2 _offsetMax;
        private Vector2 _anchoredPosition;
        private StretchMode _appliedMode = StretchMode.None;
        private bool _hasAppliedInset;
        private int _lastScreenWidth;
        private int _lastScreenHeight;
        private Rect _lastSafeArea;

        public StretchMode Mode = StretchMode.None;

        public event Action OnConvertScreen;

        private void Awake()
        {
            CacheLayout();
            RefreshScreen();
        }

        private void OnEnable()
        {
            RefreshScreen();
            ConvertScreen(Mode);
        }

        private void Update()
        {
            bool hasScreenChanged = Screen.width != _lastScreenWidth || Screen.height != _lastScreenHeight
                || Screen.safeArea != _lastSafeArea;
            if (Mode == _appliedMode && !hasScreenChanged)
                return;

            if (hasScreenChanged)
                RefreshScreen();

            ConvertScreen(Mode);
        }

        public static void InitScreen()
        {
            RectTransform uiRootRect = UIManager.Instance?.RootUiLayer;
            if (uiRootRect == null)
                return;

            _screenWidth = Screen.width;
            _screenHeight = Screen.height;
            _screenScale = _screenWidth > 0f ? uiRootRect.rect.width / _screenWidth : 0f;
        }

        public void ConvertScreen(StretchMode mode)
        {
            if (_rectTransform == null)
                CacheLayout();

            StretchMode previousMode = _appliedMode;
            Mode = mode;
            _appliedMode = mode;

#if UNITY_EDITOR || !UNITY_STANDALONE_WIN
            ApplySafeArea(mode, previousMode);
#endif
        }

        private void ApplySafeArea(StretchMode mode, StretchMode previousMode)
        {
            // 安全区偏移按父节点与屏幕对齐的布局计算。
            if (_screenWidth <= 0f || _screenHeight <= 0f)
                return;

            Rect safeArea = Screen.safeArea;
            float offsetLeft = safeArea.x * _screenScale;
            float offsetRight = (_screenWidth - safeArea.xMax) * _screenScale;
            float offsetTop = (_screenHeight - safeArea.yMax) * _screenScale;
            bool hasInset = mode switch
            {
                StretchMode.FullScreen => offsetLeft > 0f || offsetRight > 0f || offsetTop > 0f,
                StretchMode.VerticalLeft => offsetLeft > 0f,
                StretchMode.VerticalRight => offsetRight > 0f,
                _ => false,
            };

            if (_hasAppliedInset && (!hasInset || previousMode != mode))
                RestoreLayout(previousMode);
            else if (!_hasAppliedInset && !hasInset)
                return;

            _hasAppliedInset = hasInset;
            if (hasInset)
                ApplyInset(mode, offsetLeft, offsetRight, offsetTop);

            OnConvertScreen?.Invoke();
        }

        private void RefreshScreen()
        {
            InitScreen();
            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;
            _lastSafeArea = Screen.safeArea;
        }

        private void ApplyInset(StretchMode mode, float offsetLeft, float offsetRight, float offsetTop)
        {
            switch (mode)
            {
                case StretchMode.FullScreen:
                    _rectTransform.anchorMin = Vector2.zero;
                    _rectTransform.anchorMax = Vector2.one;
                    _rectTransform.SetLeft(offsetLeft);
                    _rectTransform.SetRight(offsetRight);
                    _rectTransform.SetBottom(0f);
                    _rectTransform.SetTop(offsetTop);
                    break;
                case StretchMode.VerticalLeft:
                    _rectTransform.anchoredPosition = new Vector2(_anchoredPosition.x + offsetLeft, _anchoredPosition.y);
                    break;
                case StretchMode.VerticalRight:
                    _rectTransform.anchoredPosition = new Vector2(_anchoredPosition.x - offsetRight, _anchoredPosition.y);
                    break;
            }
        }

        private void RestoreLayout(StretchMode mode)
        {
            switch (mode)
            {
                case StretchMode.FullScreen:
                    _rectTransform.anchorMin = _anchorMin;
                    _rectTransform.anchorMax = _anchorMax;
                    _rectTransform.offsetMin = _offsetMin;
                    _rectTransform.offsetMax = _offsetMax;
                    break;
                case StretchMode.VerticalLeft:
                case StretchMode.VerticalRight:
                    _rectTransform.anchoredPosition = _anchoredPosition;
                    break;
            }
        }

        private void CacheLayout()
        {
            _rectTransform = GetComponent<RectTransform>();
            _anchorMin = _rectTransform.anchorMin;
            _anchorMax = _rectTransform.anchorMax;
            _offsetMin = _rectTransform.offsetMin;
            _offsetMax = _rectTransform.offsetMax;
            _anchoredPosition = _rectTransform.anchoredPosition;
        }
    }
}
