using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public class PassUIModule : BaseUIModule<PassGUI>
    {
        public PassUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
        }

        protected override void OnShow()
        {
            AddEventListeners();
            ResetScrollViews();
        }

        protected override void OnHide()
        {
            RemoveEventListeners();
        }

        protected override void OnDispose()
        {
            RemoveEventListeners();
        }

        private void AddEventListeners()
        {
            rootGUI.BtnBack.SetClick(Hide);
            rootGUI.BtnInfo.SetClick(OnClickUnavailable);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnBack.RemoveClick(Hide);
            rootGUI.BtnInfo.RemoveClick(OnClickUnavailable);
        }

        private void ResetScrollViews()
        {
            rootGUI.ScrollRectList.StopMovement();
            rootGUI.ScrollRectList.verticalNormalizedPosition = 1f;
            rootGUI.ScrollRectList.horizontalNormalizedPosition = 0f;
        }

        private void OnClickUnavailable()
        {
            ToastHelper.InfoKey("ui.common.feature_unavailable");
        }
    }
}
