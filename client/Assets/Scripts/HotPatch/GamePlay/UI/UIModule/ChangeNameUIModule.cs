using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public class ChangeNameUIModule : BaseUIModule<ChangeNameGUI>
    {
        protected override bool HasBackMask => true;

        public ChangeNameUIModule(string prefabAddress) : base(prefabAddress)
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
            _rootGUI.BtnClose.SetClick(Hide);
        }

        protected override void RemoveShowEventListener()
        {
            _rootGUI.BtnClose.RemoveClick(Hide);
        }
    }
}
