using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public class PlayStageSelectUIModule : BaseUIModule<PlayStageSelectGUI>
    {
        public PlayStageSelectUIModule(string guiName) : base(guiName)
        {
        }

        protected override void AddShowEventListener()
        {
            _rootGUI.BtnBack.SetClick(Hide);
            _rootGUI.BtnNextStage.SetClick(ToastHelper.ShowFeatureUnavailable);
            _rootGUI.BtnPreviousStage.SetClick(ToastHelper.ShowFeatureUnavailable);
            _rootGUI.BtnStart.SetClick(ToastHelper.ShowFeatureUnavailable);
        }

        protected override void RemoveShowEventListener()
        {
            _rootGUI.BtnBack.RemoveClick(Hide);
            _rootGUI.BtnNextStage.RemoveClick(ToastHelper.ShowFeatureUnavailable);
            _rootGUI.BtnPreviousStage.RemoveClick(ToastHelper.ShowFeatureUnavailable);
            _rootGUI.BtnStart.RemoveClick(ToastHelper.ShowFeatureUnavailable);
        }
    }
}
