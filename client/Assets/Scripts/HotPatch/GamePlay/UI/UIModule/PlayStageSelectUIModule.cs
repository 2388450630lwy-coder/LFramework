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
        }

        protected override void OnHide()
        {
        }

        protected override void OnDispose()
        {
        }

        protected override void AddShowEventListener()
        {
            rootGUI.BtnBack.SetClick(Hide);
            rootGUI.BtnNextStage.SetClick(OnClickUnavailable);
            rootGUI.BtnPreviousStage.SetClick(OnClickUnavailable);
            rootGUI.BtnStart.SetClick(OnClickUnavailable);
        }

        protected override void RemoveShowEventListener()
        {
            rootGUI.BtnBack.RemoveClick(Hide);
            rootGUI.BtnNextStage.RemoveClick(OnClickUnavailable);
            rootGUI.BtnPreviousStage.RemoveClick(OnClickUnavailable);
            rootGUI.BtnStart.RemoveClick(OnClickUnavailable);
        }

        private void OnClickUnavailable()
        {
            ToastHelper.InfoKey(LocalizationKey.UiCommonFeatureUnavailable);
        }
    }
}
