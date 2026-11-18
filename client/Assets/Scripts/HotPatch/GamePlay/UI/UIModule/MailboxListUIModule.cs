using Game.Core;
using Game.Core.UI.Module;
using UIComponents;

namespace Game.GamePlay.UI
{
    public class MailboxListUIModule : BaseUIModule<MailboxListGUI>
    {
        public MailboxListUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
        }

        protected override void OnShow()
        {
            AddEventListeners();
            rootGUI.UITabControlTabs.SelectTab(rootGUI.UITabControlTabs.defaultTab, isCall: false);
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
            rootGUI.BtnClaim.SetClick(OnClickUnavailable);
            rootGUI.BtnClaim2.SetClick(OnClickUnavailable);
            rootGUI.BtnClaim3.SetClick(OnClickUnavailable);
            rootGUI.BtnClaimAll.SetClick(OnClickUnavailable);
            rootGUI.BtnClose.SetClick(Hide);
            rootGUI.BtnDeleteRead.SetClick(OnClickUnavailable);
            rootGUI.BtnInfo.SetClick(OnClickUnavailable);
            rootGUI.BtnUnavailable.SetClick(OnClickUnavailable);
            rootGUI.UITabControlTabs.AddSelectListener(OnTabSelected);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnClaim.RemoveClick(OnClickUnavailable);
            rootGUI.BtnClaim2.RemoveClick(OnClickUnavailable);
            rootGUI.BtnClaim3.RemoveClick(OnClickUnavailable);
            rootGUI.BtnClaimAll.RemoveClick(OnClickUnavailable);
            rootGUI.BtnClose.RemoveClick(Hide);
            rootGUI.BtnDeleteRead.RemoveClick(OnClickUnavailable);
            rootGUI.BtnInfo.RemoveClick(OnClickUnavailable);
            rootGUI.BtnUnavailable.RemoveClick(OnClickUnavailable);
            rootGUI.UITabControlTabs.RemoveSelectListener(OnTabSelected);
        }

        private void OnTabSelected(UITab tab)
        {
            ResetScrollViews();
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
