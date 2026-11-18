using Game.Core;
using Game.Core.UI.Module;
using UIComponents;

namespace Game.GamePlay.UI
{
    public class RankingUIModule : BaseUIModule<RankingGUI>
    {
        public RankingUIModule(string moduleName) : base(moduleName)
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
            rootGUI.BtnBack.SetClick(Hide);
            rootGUI.BtnInfo.SetClick(OnClickUnavailable);
            rootGUI.UITabControlTabs.AddSelectListener(OnTabSelected);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnBack.RemoveClick(Hide);
            rootGUI.BtnInfo.RemoveClick(OnClickUnavailable);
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
