using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Core.UI.Module;
using UnityEngine;

namespace Game.GamePlay.UI
{
    public class LoadingUIModule : BaseUIModule<LoadingGUI>
    {
        private const float ProgressCompleteThreshold = 0.95f;
        private const float ProgressSnapEpsilon = 0.001f;
        private const float ProgressLerpFactor = 0.1f;

        private float _origProgress;
        private float _targetProgress;
        private bool _isChange;
        private bool _isSmoothing;

        public LoadingUIModule(string moduleName) : base(moduleName)
        {
        }

        // 加载界面要立刻盖住场景，不播默认淡入。
        protected override bool UseDefaultAnim => false;

        protected override void OnInit()
        {
        }

        protected override void OnShow()
        {
            _isChange = false;
            _targetProgress = 0f;
            _origProgress = 0f;
            if (rootGUI != null)
            {
                rootGUI.SliderProgress.SetValue(0f);
                rootGUI.TxtProgress.SetText("0%");
            }

            if (_isSmoothing)
                return;

            _isSmoothing = true;
            SmoothProgressAsync().Forget();
        }

        protected override void AddShowEventListener()
        {
            RegisterEvent<GameLoadProgressEvent>(OnGameLoadProgress);
        }

        protected override void RemoveShowEventListener()
        {
            UnregisterEvent<GameLoadProgressEvent>(OnGameLoadProgress);
        }

        protected override void OnHide()
        {
            _isSmoothing = false;
            _isChange = false;
            _origProgress = 0f;
            _targetProgress = 0f;
        }

        protected override void OnDispose()
        {
            _isSmoothing = false;
        }

        private void OnGameLoadProgress(GameLoadProgressEvent evt)
        {
            float progress = Mathf.Clamp01(evt.NormalizedProgress);
            if (progress < _origProgress)
            {
                _origProgress = progress;
                if (rootGUI != null)
                    rootGUI.SliderProgress.SetValue(progress);
            }

            _targetProgress = progress;
            _isChange = true;
        }

        private async UniTaskVoid SmoothProgressAsync()
        {
            while (_isSmoothing && IsShow)
            {
                if (rootGUI != null && _isChange)
                {
                    _origProgress = Mathf.Lerp(_origProgress, _targetProgress, ProgressLerpFactor);
                    if (_targetProgress >= 1f && _origProgress >= ProgressCompleteThreshold)
                    {
                        _origProgress = 1f;
                        _isChange = false;
                    }
                    else if (Mathf.Abs(_targetProgress - _origProgress) <= ProgressSnapEpsilon)
                    {
                        _origProgress = _targetProgress;
                        _isChange = false;
                    }

                    rootGUI.SliderProgress.SetValue(_origProgress);
                    rootGUI.TxtProgress.SetText(_origProgress >= 1f ? "100%" : $"{_origProgress * 100f:0}%");
                }

                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            _isSmoothing = false;
        }
    }
}
