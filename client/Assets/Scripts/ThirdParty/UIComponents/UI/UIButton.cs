using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UIComponents
{
    [AddComponentMenu("UIComponents/UIButton", 10)]
    public class UIButton : Button
    {
        private const float ClickAnimationHalfDurationFactor = 0.5f;
        private const float RaycastBoundaryTolerance = 0.001f;

        [Header("点击冷却时间（秒），防止重复点击")]
        [SerializeField]
        private float _clickCooldown = 0.5f;

        [Header("是否启用点击动画")]
        [SerializeField]
        private bool _enableClickAnimation = true;

        [Header("点击动画缩放比例")]
        [SerializeField]
        private float _clickAnimationScale = 0.9f;

        [Header("点击动画持续时间（秒）")]
        [SerializeField]
        private float _clickAnimationDuration = 0.1f;

        [Header("长按")]
        public bool isLongPress;
        public UnityEvent onLongPress;
        public float LongPressDuration = 0.9f;

        public UnityEvent onPressDown;
        public UnityEvent onPressUp;

        private float _lastClickTime;
        private Vector3 _originalScale;
        private Graphic[] _raycastGraphics;
        private Vector4[] _originalRaycastPaddings;

        private bool _isScaleAnimating;
        private float _scaleAnimationElapsed;
        private float _scaleAnimationSegmentDuration;
        private Vector3 _scaleAnimationFrom;
        private Vector3 _scaleAnimationTo;

        private bool _isPressing;
        private bool _longPressHandled;
        private float _pressedTime;

#if UNITY_EDITOR
        protected override void Reset()
        {
            base.Reset();
            transition = Transition.None;
        }
#endif

        protected override void Awake()
        {
            base.Awake();
            _originalScale = transform.localScale;
            _raycastGraphics = GetComponentsInChildren<Graphic>(true);
            _originalRaycastPaddings = new Vector4[_raycastGraphics.Length];
            for (int i = 0; i < _raycastGraphics.Length; i++)
                _originalRaycastPaddings[i] = _raycastGraphics[i].raycastPadding;
        }

        protected override void OnDisable()
        {
            _isScaleAnimating = false;
            SetAnimatedScale(_originalScale);
            base.OnDisable();
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            if (!CanHandlePointerInput())
                return;

            base.OnPointerDown(eventData);

            _isPressing = true;
            _longPressHandled = false;
            _pressedTime = Time.realtimeSinceStartup;
            onPressDown?.Invoke();

            if (_enableClickAnimation)
                BeginScaleAnimation(_originalScale, _originalScale * _clickAnimationScale);
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            if (!CanHandlePointerInput())
                return;

            if (!_longPressHandled)
            {
                base.OnPointerUp(eventData);
                onPressUp?.Invoke();
            }

            _isPressing = false;

            if (_enableClickAnimation)
                BeginScaleAnimation(transform.localScale, _originalScale);
        }

        public override void OnPointerClick(PointerEventData eventData)
        {
            TryInvokeClick(() => base.OnPointerClick(eventData));
        }

        public override void OnSubmit(BaseEventData eventData)
        {
            TryInvokeClick(() => base.OnSubmit(eventData));
        }

        public override void OnPointerExit(PointerEventData eventData)
        {
            base.OnPointerExit(eventData);
            _isPressing = false;
        }

        private void Update()
        {
            if (isLongPress && _isPressing && Time.realtimeSinceStartup - _pressedTime >= LongPressDuration)
            {
                _isPressing = false;
                _longPressHandled = true;
                onLongPress?.Invoke();
            }

            if (!_isScaleAnimating)
                return;

            _scaleAnimationElapsed += Time.unscaledDeltaTime;
            if (_scaleAnimationElapsed >= _scaleAnimationSegmentDuration)
            {
                SetAnimatedScale(_scaleAnimationTo);
                _isScaleAnimating = false;
                return;
            }

            float t = _scaleAnimationElapsed / _scaleAnimationSegmentDuration;
            SetAnimatedScale(Vector3.Lerp(_scaleAnimationFrom, _scaleAnimationTo, t));
        }

        private void TryInvokeClick(Action invoke)
        {
            if (!CanHandlePointerInput() || _longPressHandled || !TryConsumeClickCooldown())
                return;

            invoke();
        }

        private void BeginScaleAnimation(Vector3 from, Vector3 to)
        {
            _scaleAnimationFrom = from;
            _scaleAnimationTo = to;
            _scaleAnimationElapsed = 0f;
            _scaleAnimationSegmentDuration = _clickAnimationDuration * ClickAnimationHalfDurationFactor;

            if (_scaleAnimationSegmentDuration <= 0f)
            {
                SetAnimatedScale(to);
                _isScaleAnimating = false;
                return;
            }

            _isScaleAnimating = true;
            SetAnimatedScale(from);
        }

        private void SetAnimatedScale(Vector3 scale)
        {
            transform.localScale = scale;
            if (_raycastGraphics == null)
                return;

            // 补偿缩放并预留浮点容差，避免最外沿在动画期间漏判。
            float scaleRatio = _originalScale.x / scale.x;
            for (int i = 0; i < _raycastGraphics.Length; i++)
            {
                Graphic graphic = _raycastGraphics[i];
                if (graphic == null)
                    continue;

                RectTransform rectTransform = graphic.rectTransform;
                Rect rect = rectTransform.rect;
                Vector3 pivot = rectTransform.InverseTransformPoint(transform.position);
                var bounds = new Vector4(rect.xMin - pivot.x, rect.yMin - pivot.y,
                    pivot.x - rect.xMax, pivot.y - rect.yMax);
                graphic.raycastPadding = _originalRaycastPaddings[i] * scaleRatio + bounds * (scaleRatio - 1f);
                if (scaleRatio != 1f)
                    graphic.raycastPadding -= Vector4.one * RaycastBoundaryTolerance;
            }
        }

        private bool CanHandlePointerInput()
        {
            return IsActive() && IsInteractable();
        }

        private bool TryConsumeClickCooldown()
        {
            if (_clickCooldown <= 0f)
                return true;

            float currentTime = Time.unscaledTime;
            if (currentTime - _lastClickTime < _clickCooldown)
                return false;

            _lastClickTime = currentTime;
            return true;
        }
    }
}
