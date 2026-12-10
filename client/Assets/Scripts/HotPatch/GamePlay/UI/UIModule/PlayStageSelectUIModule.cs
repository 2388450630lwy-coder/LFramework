using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public class PlayStageSelectUIModule : BaseUIModule<PlayStageSelectGUI>
    {
        public PlayStageSelectUIModule(string prefabAddress) : base(prefabAddress)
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
            _rootGUI.BtnBack.SetClick(Hide);
            _rootGUI.BtnNextStage.SetClick(OnClickUnavailable);
            _rootGUI.BtnPreviousStage.SetClick(OnClickUnavailable);
            _rootGUI.BtnStart.SetClick(OnClickUnavailable);
        }

        protected override void RemoveShowEventListener()
        {
            _rootGUI.BtnBack.RemoveClick(Hide);
            _rootGUI.BtnNextStage.RemoveClick(OnClickUnavailable);
            _rootGUI.BtnPreviousStage.RemoveClick(OnClickUnavailable);
            _rootGUI.BtnStart.RemoveClick(OnClickUnavailable);
        }

        private void OnClickUnavailable()
        {
            ToastHelper.InfoKey(LocalizationKey.UiCommonFeatureUnavailable);
        }
    }
}
