using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Core.UI.Module;
using Game.GamePlay.Controller;

namespace Game.GamePlay.UI
{
    public class SettingUIModule : BaseUIModule<SettingGUI>
    {
        protected override bool IsShowMask => true;

        public SettingUIModule(string moduleName) : base(moduleName)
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
            rootGUI.BtnLanguage.SetClick(OnClickLanguage);
            rootGUI.BtnClose.SetClick(Hide);
            rootGUI.BtnLogout.SetClick(OnClickSwitchAccount);
            RegisterEvent<LanguageChangedEvent>(OnLanguageChanged);
        }

        protected override void RemoveShowEventListener()
        {
            rootGUI.BtnLanguage.RemoveClick(OnClickLanguage);
            rootGUI.BtnClose.RemoveClick(Hide);
            rootGUI.BtnLogout.RemoveClick(OnClickSwitchAccount);
            UnregisterEvent<LanguageChangedEvent>(OnLanguageChanged);
        }

        private void OnClickLanguage()
        {
            UIManager.Instance.OpenAbove(UIModuleName.LANGUAGE_MODULE);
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
            if (rootGUI?.TxtLanguage == null || LocalizationManager.Instance == null)
                return;

            rootGUI.TxtLanguage.SetText(LocalizationManager.Instance.CurrentLanguage.GetDisplayName());
        }
    }
}
