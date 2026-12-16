using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public class ChangeNameUIModule : BaseUIModule<ChangeNameGUI>
    {
        protected override bool HasBackMask => true;

        public ChangeNameUIModule(string guiName) : base(guiName)
        {
        }

        protected override void AddShowEventListener()
        {
            _rootGUI.BtnClose.SetClick(Hide);
        }

        protected override void RemoveShowEventListener()
        {
            _rootGUI.BtnClose.RemoveClick(Hide);
        }
    }
}
