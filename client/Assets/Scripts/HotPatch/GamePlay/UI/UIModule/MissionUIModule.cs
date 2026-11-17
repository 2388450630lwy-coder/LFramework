using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public class MissionUIModule : BaseUIModule<MissionGUI>
    {
        public MissionUIModule(string moduleName) : base(moduleName)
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

        private void AddEventListeners()
        {
            rootGUI.BtnBack.SetClick(Hide);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnBack.RemoveClick(Hide);
        }

        protected override void OnDispose()
        {
        }
    }
}