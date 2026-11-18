using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public class SaveModeUIModule : BaseUIModule<SaveModeGUI>
    {
        public SaveModeUIModule(string moduleName) : base(moduleName)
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
            rootGUI.BtnExit.SetClick(Hide);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnExit.RemoveClick(Hide);
        }
    }
}
