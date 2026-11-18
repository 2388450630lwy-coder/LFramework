using Game.Core;
using Game.Core.UI.Module;
using UIComponents;

namespace Game.GamePlay.UI
{
    public class AcheivementUIModule : BaseUIModule<AcheivementGUI>
    {
        public AcheivementUIModule(string moduleName) : base(moduleName)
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
            rootGUI.UITabControlTabs.AddSelectListener(OnTabSelected);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnAddCoin.RemoveClick(OnClickUnavailable);
            rootGUI.BtnAddEnergy.RemoveClick(OnClickUnavailable);
            rootGUI.BtnAddGemDiamond.RemoveClick(OnClickUnavailable);
            rootGUI.BtnAddGemTriangle.RemoveClick(OnClickUnavailable);
            rootGUI.BtnBack.RemoveClick(Hide);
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
