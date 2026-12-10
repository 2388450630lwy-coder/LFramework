using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public class ReconnectUIModule : BaseUIModule<ReconnectGUI>
    {
        public ReconnectUIModule(string prefabAddress) : base(prefabAddress)
        {
        }

        protected override void OnInit() { }
        protected override void OnShow() { }
        protected override void OnHide() { }
        protected override void OnDispose() { }
    }
}
