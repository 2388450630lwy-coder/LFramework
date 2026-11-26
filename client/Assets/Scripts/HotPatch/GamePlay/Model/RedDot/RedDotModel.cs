using Game.Core;
using Game.Core.Internal;

namespace Game.GamePlay.Model
{
    public sealed class RedDotModel : GameModel<RedDotModel>
    {
        private readonly ManagedObjectRegistry _modules = new();

        protected override void OnInit()
        {
            _modules.Register<AnnouncementRedDotModule>();
        }

        public override void Dispose()
        {
            _modules.Dispose();
        }
    }
}
