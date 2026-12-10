using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Core.UI.Module;
using Game.GamePlay.Controller;

namespace Game.GamePlay.UI
{
    public class SettingUIModule : BaseUIModule<SettingGUI>
    {
        protected override bool HasBackMask => true;

        public SettingUIModule(string prefabAddress) : base(prefabAddress)
        {
        }

        protected override void OnInit()
        {
        }

        protected override void OnShow()
        {
            RefreshLanguageLabel();
        }

        protected override void OnHide()
        {
        }

        protected override void OnDispose()
        {
        }

        protected override void AddShowEventListener()
        {
            _rootGUI.BtnLanguage.SetClick(OnClickLanguage);
            _rootGUI.BtnClose.SetClick(Hide);
            _rootGUI.BtnLogout.SetClick(OnClickSwitchAccount);
            RegisterEvent<LanguageChangedEvent>(OnLanguageChanged);
        }

        protected override void RemoveShowEventListener()
        {
            _rootGUI.BtnLanguage.RemoveClick(OnClickLanguage);
            _rootGUI.BtnClose.RemoveClick(Hide);
            _rootGUI.BtnLogout.RemoveClick(OnClickSwitchAccount);
            UnregisterEvent<LanguageChangedEvent>(OnLanguageChanged);
        }

        private void OnClickLanguage()
        {
            UIManager.Instance.Navigate(UIModuleName.LANGUAGE_MODULE);
        }

        private void OnClickSwitchAccount()
        {
            LogoutController.LogoutAsync().Forget();
        }

        private void OnLanguageChanged(LanguageChangedEvent change)
        {
            RefreshLanguageLabel();
        }

        private void RefreshLanguageLabel()
        {
            if (_rootGUI?.TxtLanguage == null || LocalizationManager.Instance == null)
                return;

            _rootGUI.TxtLanguage.SetText(LocalizationManager.Instance.CurrentLanguage.GetDisplayName());
        }
    }
}
