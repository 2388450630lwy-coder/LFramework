using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public class SaveModeUIModule : BaseUIModule<SaveModeGUI>
    {
        public SaveModeUIModule(string prefabAddress) : base(prefabAddress)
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
            _rootGUI.BtnExit.SetClick(Hide);
        }

        protected override void RemoveShowEventListener()
        {
            _rootGUI.BtnExit.RemoveClick(Hide);
        }
    }
}
