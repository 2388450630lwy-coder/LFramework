using cfg;
using Cysharp.Threading.Tasks;
using Fantasy;
using Game.Core;
using Game.GamePlay.Service;

namespace Game.GamePlay.Model
{
    public sealed class PlayerModel : GameModel<PlayerModel>
    {
        public long PlayerId { get; private set; }
        public string Nickname { get; private set; } = string.Empty;
        public int Level { get; private set; }
        public long Experience { get; private set; }
        public int AvatarId { get; private set; }
        public int AvatarFrameId { get; private set; }
        public bool HasPlayer => PlayerId != 0;

        protected override void OnInit()
        {
            Reset();
        }

        public override void Dispose()
        {
            ClearData();
        }

        public UniTask<bool> LoadAsync()
        {
            return PlayerService.Instance.LoadAsync();
        }

        public UniTask<bool> SetAppearanceAsync(ItemType itemType, int appearanceId)
        {
            if (!HasPlayer || !ItemModel.Instance.HasAppearance(itemType, appearanceId))
                return UniTask.FromResult(false);

            return PlayerService.Instance.SetAppearanceAsync(itemType, appearanceId);
        }

        internal void Apply(PlayerProfile profile)
        {
            if (profile == null)
                return;

            PlayerId = profile.PlayerId;
            Nickname = profile.Nickname;
            Level = profile.Level;
            Experience = profile.Experience;
            AvatarId = profile.AvatarId;
            AvatarFrameId = profile.AvatarFrameId;
            ItemModel.Instance.Apply(profile.Items, profile.ServerTimeUtc);
            EventManager.Instance.BroadcastEvent(new PlayerDataChangedEvent());
        }

        internal void Reset()
        {
            ClearData();
            EventManager.Instance?.BroadcastEvent(new PlayerDataChangedEvent());
        }

        private void ClearData()
        {
            PlayerId = 0;
            Nickname = string.Empty;
            Level = 0;
            Experience = 0;
            AvatarId = 0;
            AvatarFrameId = 0;
        }
    }
}
