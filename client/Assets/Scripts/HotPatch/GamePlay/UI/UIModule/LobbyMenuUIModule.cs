using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public class LobbyMenuUIModule : BaseUIModule<LobbyMenuGUI>
    {
        protected override bool HasBackMask => true;

        public LobbyMenuUIModule(string guiName) : base(guiName)
        {
        }

        protected override void OnInit()
        {
        }

        protected override void OnShow()
        {
        }

        protected override void AddShowEventListener()
        {
            _rootGUI.BtnSetting.SetClick(OnClickSetting);
            _rootGUI.BtnAchievement.SetClick(OnClickAchievement);
            _rootGUI.BtnDailyLogin.SetClick(OnClickDailyLogin);
            _rootGUI.BtnInBox.SetClick(OnClickInBox);
            _rootGUI.BtnSaveMode.SetClick(OnClickSaveMode);
        }

        protected override void RemoveShowEventListener()
        {
            _rootGUI.BtnSetting.RemoveClick(OnClickSetting);
            _rootGUI.BtnAchievement.RemoveClick(OnClickAchievement);
            _rootGUI.BtnDailyLogin.RemoveClick(OnClickDailyLogin);
            _rootGUI.BtnInBox.RemoveClick(OnClickInBox);
            _rootGUI.BtnSaveMode.RemoveClick(OnClickSaveMode);
        }

        private void OnClickSetting()
        {
            UIManager.Instance.Open(UIModuleName.SETTING_MODULE);
        }

        private void OnClickAchievement()
        {
            UIManager.Instance.Open(UIModuleName.ACHIEVEMENT_MODULE);
        }

        private void OnClickDailyLogin()
        {
            UIManager.Instance.Open(UIModuleName.DAILY_LOGIN_MODULE);
        }

        private void OnClickInBox()
        {
            UIManager.Instance.Open(UIModuleName.INBOX_MODULE);
        }

        private void OnClickSaveMode()
        {
            UIManager.Instance.Open(UIModuleName.SAVE_MODE_MODULE);
        }

        protected override void OnHide()
        {
        }

        protected override void OnDispose()
        {
        }
    }
}