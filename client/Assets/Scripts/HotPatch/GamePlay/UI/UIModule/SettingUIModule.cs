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
            RegisterEvent<LanguageChangedEvent>(OnLanguageChanged);
        }

        protected override void RemoveShowEventListener()
        {
            rootGUI.BtnLanguage.RemoveClick(OnClickLanguage);
            rootGUI.BtnClose.RemoveClick(Hide);
            UnregisterEvent<LanguageChangedEvent>(OnLanguageChanged);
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