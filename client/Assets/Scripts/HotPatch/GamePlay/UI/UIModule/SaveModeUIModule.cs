using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public class SaveModeUIModule : BaseUIModule<SaveModeGUI>
    {
        public SaveModeUIModule(string guiName) : base(guiName)
        {
        }

        protected override void AddShowEventListener()
        {
            _rootGUI.BtnExit.SetClick(Hide);
        }

        protected override void RemoveShowEventListener()
        {
            _rootGUI.BtnExit.RemoveClick(Hide);
        }
    }
}
