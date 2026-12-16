using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public class ReconnectUIModule : BaseUIModule<ReconnectGUI>
    {
        protected override bool BlocksInputBelow => true;

        public ReconnectUIModule(string guiName) : base(guiName)
        {
        }
    }
}
