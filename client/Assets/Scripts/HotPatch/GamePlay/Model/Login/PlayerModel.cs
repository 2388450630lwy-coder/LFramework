using Fantasy;
using Game.Core;

namespace Game.GamePlay.Model
{
    public sealed class PlayerModel : GameModel<PlayerModel>
    {
        public long PlayerId { get; private set; }
        public string Nickname { get; private set; } = string.Empty;
        public int Level { get; private set; }
        public long Experience { get; private set; }
        public bool HasPlayer => PlayerId != 0;

        protected override void OnInit()
        {
            Reset();
        }

        public override void Dispose()
        {
            Reset();
        }

        internal void Apply(PlayerProfile profile)
        {
            PlayerId = profile.PlayerId;
            Nickname = profile.Nickname;
            Level = profile.Level;
            Experience = profile.Experience;
        }

        internal void Reset()
        {
            PlayerId = 0;
            Nickname = string.Empty;
            Level = 0;
            Experience = 0;
        }
    }
}
