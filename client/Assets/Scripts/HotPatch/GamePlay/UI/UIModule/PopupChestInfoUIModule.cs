using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public class PopupChestInfoUIModule : BaseUIModule<PopupChestInfoGUI>
    {
        public PopupChestInfoUIModule(string moduleName) : base(moduleName)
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
            rootGUI.BtnClose.SetClick(Hide);
            rootGUI.BtnConfirm.SetClick(Hide);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnClose.RemoveClick(Hide);
            rootGUI.BtnConfirm.RemoveClick(Hide);
        }
    }
}
