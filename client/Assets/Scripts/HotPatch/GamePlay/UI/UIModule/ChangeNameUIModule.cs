using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public class ChangeNameUIModule : BaseUIModule<ChangeNameGUI>
    {
        protected override bool IsShowMask => true;

        public ChangeNameUIModule(string moduleName) : base(moduleName)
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
            rootGUI.BtnClose.SetClick(Hide);
        }

        protected override void RemoveShowEventListener()
        {
            rootGUI.BtnClose.RemoveClick(Hide);
        }
    }
}
