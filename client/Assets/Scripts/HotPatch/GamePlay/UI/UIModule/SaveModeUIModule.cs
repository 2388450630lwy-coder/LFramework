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
        }

        protected override void OnHide()
        {
        }

        protected override void OnDispose()
        {
        }

        protected override void AddShowEventListener()
        {
            rootGUI.BtnExit.SetClick(Hide);
        }

        protected override void RemoveShowEventListener()
        {
            rootGUI.BtnExit.RemoveClick(Hide);
        }
    }
}
