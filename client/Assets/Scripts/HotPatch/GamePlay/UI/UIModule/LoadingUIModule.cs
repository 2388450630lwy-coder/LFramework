using Game.Core;
using Game.Core.UI.Module;
using UnityEngine;

namespace Game.GamePlay.UI
{
    public class LoadingUIModule : BaseUIModule<LoadingGUI>
    {
        private float _progress;

        public LoadingUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
        }

        protected override void OnShow()
        {
            RegisterEvent<GameLoadProgressEvent>(OnGameLoadProgress);
        }

        protected override void OnHide()
        {
            UnregisterAllEvents();
            _progress = 0f;
        }

        protected override void OnDispose()
        {
        }

        private void OnGameLoadProgress(GameLoadProgressEvent evt)
        {
            if (rootGUI == null)
                return;

            _progress = evt.NormalizedProgress;
            float progress = Mathf.Clamp01(_progress);
            rootGUI.SliderProgress.SetValue(progress);
            rootGUI.TxtProgress.SetText($"{progress * 100f:0}%");
        }
    }
}
