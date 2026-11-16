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
            rootGUI.BtnSetting.SetClick(OnClickSetting);
            rootGUI.BtnAchievement.SetClick(OnClickAchievement);
        }

        protected override void OnShow()
        {
            AddEventListeners();
        }

        private void AddEventListeners()
        {
            rootGUI.BtnSetting.SetClick(OnClickSetting);
            rootGUI.BtnAchievement.SetClick(OnClickAchievement);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnSetting.RemoveClick(OnClickSetting);
            rootGUI.BtnAchievement.RemoveClick(OnClickAchievement);
        }

        private void OnClickSetting()
        {
        }

        private void OnClickAchievement()
        {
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