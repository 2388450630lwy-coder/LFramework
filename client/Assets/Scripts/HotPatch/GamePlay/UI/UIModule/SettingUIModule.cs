using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public class SettingUIModule : BaseUIModule<SettingGUI>
    {
        public SettingUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
        }

        protected override void OnShow()
        {
            AddEventListeners();
            RefreshLanguageLabel();
            RegisterEvent<LanguageChangedEvent>(OnLanguageChanged);
        }

        protected override void OnHide()
        {
            RemoveEventListeners();
            UnregisterEvent<LanguageChangedEvent>(OnLanguageChanged);
        }

        protected override void OnDispose()
        {
            rootGUI.BtnLanguage.RemoveClick(OnClickLanguage);
        }

        private void AddEventListeners()
        {
            rootGUI.BtnLanguage.SetClick(OnClickLanguage);
            rootGUI.BtnClose.SetClick(Hide);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnLanguage.RemoveClick(OnClickLanguage);
            rootGUI.BtnClose.RemoveClick(Hide);
        }

        private void OnClickLanguage()
        {
            UIManager.Instance.OpenAbove(UIModuleName.LANGUAGE_MODULE);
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