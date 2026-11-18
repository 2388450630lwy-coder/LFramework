using Game.Core;
using Game.Core.UI.Module;
using UIComponents;

namespace Game.GamePlay.UI
{
    public class MissionUIModule : BaseUIModule<MissionGUI>
    {
        public MissionUIModule(string moduleName) : base(moduleName)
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
            rootGUI.BtnAddCoin.SetClick(OnClickUnavailable);
            rootGUI.BtnAddEnergy.SetClick(OnClickUnavailable);
            rootGUI.BtnAddGemDiamond.SetClick(OnClickUnavailable);
            rootGUI.BtnAddGemTriangle.SetClick(OnClickUnavailable);
            rootGUI.BtnBack.SetClick(Hide);
            rootGUI.BtnClaim.SetClick(OnClickUnavailable);
            rootGUI.BtnGo.SetClick(OnClickUnavailable);
            rootGUI.BtnGo2.SetClick(OnClickUnavailable);
            rootGUI.BtnGo3.SetClick(OnClickUnavailable);
            rootGUI.BtnGo4.SetClick(OnClickUnavailable);
            rootGUI.BtnInfo.SetClick(OnClickUnavailable);
            rootGUI.BtnWatch.SetClick(OnClickUnavailable);
            rootGUI.UITabControlTabs.AddSelectListener(OnTabSelected);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnAddCoin.RemoveClick(OnClickUnavailable);
            rootGUI.BtnAddEnergy.RemoveClick(OnClickUnavailable);
            rootGUI.BtnAddGemDiamond.RemoveClick(OnClickUnavailable);
            rootGUI.BtnAddGemTriangle.RemoveClick(OnClickUnavailable);
            rootGUI.BtnBack.RemoveClick(Hide);
            rootGUI.BtnClaim.RemoveClick(OnClickUnavailable);
            rootGUI.BtnGo.RemoveClick(OnClickUnavailable);
            rootGUI.BtnGo2.RemoveClick(OnClickUnavailable);
            rootGUI.BtnGo3.RemoveClick(OnClickUnavailable);
            rootGUI.BtnGo4.RemoveClick(OnClickUnavailable);
            rootGUI.BtnInfo.RemoveClick(OnClickUnavailable);
            rootGUI.BtnWatch.RemoveClick(OnClickUnavailable);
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
