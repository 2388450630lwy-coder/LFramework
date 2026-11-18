using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public class PlayStageSelectUIModule : BaseUIModule<PlayStageSelectGUI>
    {
        public PlayStageSelectUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
        }

        protected override void OnShow()
        {
            AddEventListeners();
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
            rootGUI.BtnNextStage.SetClick(OnClickUnavailable);
            rootGUI.BtnPreviousStage.SetClick(OnClickUnavailable);
            rootGUI.BtnStart.SetClick(OnClickUnavailable);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnBack.RemoveClick(Hide);
            rootGUI.BtnNextStage.RemoveClick(OnClickUnavailable);
            rootGUI.BtnPreviousStage.RemoveClick(OnClickUnavailable);
            rootGUI.BtnStart.RemoveClick(OnClickUnavailable);
        }

        private void OnClickUnavailable()
        {
            ToastHelper.InfoKey("ui.common.feature_unavailable");
        }
    }
}
