using Game.Core;
using Game.Core.UI.Module;
using UIComponents;

namespace Game.GamePlay.UI
{
    public class ChatUIModule : BaseUIModule<ChatGUI>
    {
        public ChatUIModule(string moduleName) : base(moduleName)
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
            rootGUI.BtnClaim.SetClick(OnClickUnavailable);
            rootGUI.BtnSend.SetClick(OnClickUnavailable);
            rootGUI.UITabControlTabs.AddSelectListener(OnTabSelected);
            rootGUI.InputInputField02.onSubmit.AddListener(OnSubmitMessage);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnBack.RemoveClick(Hide);
            rootGUI.BtnClaim.RemoveClick(OnClickUnavailable);
            rootGUI.BtnSend.RemoveClick(OnClickUnavailable);
            rootGUI.UITabControlTabs.RemoveSelectListener(OnTabSelected);
            rootGUI.InputInputField02.onSubmit.RemoveListener(OnSubmitMessage);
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

        private void OnSubmitMessage(string message)
        {
            if (!string.IsNullOrWhiteSpace(message))
                OnClickUnavailable();
        }

        private void OnClickUnavailable()
        {
            ToastHelper.InfoKey("ui.common.feature_unavailable");
        }
    }
}
