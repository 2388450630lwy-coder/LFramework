using Game.Core.UI.Module;
using Game.Core;

namespace Game.GamePlay.UI
{
    public class LobbyMenuUIModule : BaseUIModule<LobbyMenuGUI>
    {
        public LobbyMenuUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
        }

        protected override void OnShow()
        {
            AddEventListeners();
        }

        private void AddEventListeners()
        {
            rootGUI.BtnSetting.SetClick(OnClickSetting);
            rootGUI.BtnAchievement.SetClick(OnClickAchievement);
            rootGUI.BtnDailyLogin.SetClick(OnClickDailyLogin);
            rootGUI.BtnInBox.SetClick(OnClickInBox);
            rootGUI.BtnSaveMode.SetClick(OnClickSaveMode);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnSetting.RemoveClick(OnClickSetting);
            rootGUI.BtnAchievement.RemoveClick(OnClickAchievement);
            rootGUI.BtnDailyLogin.RemoveClick(OnClickDailyLogin);
            rootGUI.BtnInBox.RemoveClick(OnClickInBox);
            rootGUI.BtnSaveMode.RemoveClick(OnClickSaveMode);
        }

        private void OnClickSetting()
        {
            UIManager.Instance.OpenAbove(UIModuleName.SETTING_MODULE);
        }

        private void OnClickAchievement()
        {
            UIManager.Instance.Open(UIModuleName.ACHIEVEMENT_MODULE);
        }

        private void OnClickDailyLogin()
        {
            UIManager.Instance.OpenAbove(UIModuleName.DAILY_LOGIN_MODULE);
        }

        private void OnClickInBox()
        {
            UIManager.Instance.OpenAbove(UIModuleName.INBOX_MODULE);
        }

        private void OnClickSaveMode()
        {
            UIManager.Instance.Open(UIModuleName.SAVE_MODE_MODULE);
        }

        protected override void OnHide()
        {
            RemoveEventListeners();
        }

        protected override void OnDispose()
        {
        }
    }
}