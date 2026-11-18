using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public class ClanUIModule : BaseUIModule<ClanGUI>
    {
        public ClanUIModule(string moduleName) : base(moduleName)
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
            rootGUI.BtnAction2.SetClick(OnClickUnavailable);
            rootGUI.BtnBack.SetClick(Hide);
            rootGUI.BtnInfo.SetClick(OnClickUnavailable);
            rootGUI.BtnLeave.SetClick(OnClickUnavailable);
            rootGUI.BtnSearch.SetClick(OnClickUnavailable);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnAction2.RemoveClick(OnClickUnavailable);
            rootGUI.BtnBack.RemoveClick(Hide);
            rootGUI.BtnInfo.RemoveClick(OnClickUnavailable);
            rootGUI.BtnLeave.RemoveClick(OnClickUnavailable);
            rootGUI.BtnSearch.RemoveClick(OnClickUnavailable);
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
