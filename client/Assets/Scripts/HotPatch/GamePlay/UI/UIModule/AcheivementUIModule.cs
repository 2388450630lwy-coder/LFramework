using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public class AcheivementUIModule : BaseUIModule<AcheivementGUI>
    {
        public AcheivementUIModule(string moduleName) : base(moduleName)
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
        }

        private void AddEventListeners()
        {
            rootGUI.BtnBack.SetClick(Hide);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnBack.RemoveClick(Hide);
        }
    }
}