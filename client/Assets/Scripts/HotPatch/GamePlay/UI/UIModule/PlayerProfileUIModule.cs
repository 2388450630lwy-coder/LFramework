using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public class PlayerProfileUIModule : BaseUIModule<PlayerProfileGUI>
    {
        public PlayerProfileUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
        }

        protected override void OnShow()
        {
            AddEventListeners();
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
            rootGUI.BtnChangeName.SetClick(OnClickUnavailable);
            rootGUI.BtnClose.SetClick(Hide);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnChangeName.RemoveClick(OnClickUnavailable);
            rootGUI.BtnClose.RemoveClick(Hide);
        }

        private void OnClickUnavailable()
        {
            ToastHelper.InfoKey("ui.common.feature_unavailable");
        }
    }
}
