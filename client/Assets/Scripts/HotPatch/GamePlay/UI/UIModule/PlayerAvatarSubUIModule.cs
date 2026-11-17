using Game.Core;
using Game.Core.UI.Atlas;
using Game.Core.UI.Module;
using Game.GamePlay.Model;

namespace Game.GamePlay.UI
{
    public class PlayerAvatarSubUIModule : SubUIModule<PlayerAvatarGUI>
    {
        protected override void OnInit()
        {
        }

        protected override void OnDispose()
        {
        }

        protected override void AddShowEventListener()
        {
            rootGUI.BtnPlayerAvatar.SetClick(OnClickPlayerAvatar);
            RegisterEvent<PlayerDataChangedEvent>(OnPlayerDataChanged);
        }

        protected override void RemoveShowEventListener()
        {
            rootGUI.BtnPlayerAvatar.RemoveClick(OnClickPlayerAvatar);
            UnregisterEvent<PlayerDataChangedEvent>(OnPlayerDataChanged);
        }

        private void OnClickPlayerAvatar()
        {
            UIManager.Instance.OpenAbove(UIModuleName.PLAYER_PROFILE_MODULE);
        }

        protected override void OnShow()
        {
            RefreshAvatar();
        }

        private void OnPlayerDataChanged(PlayerDataChangedEvent change)
        {
            RefreshAvatar();
        }

        private void RefreshAvatar()
        {
            if (rootGUI == null)
                return;

            string avatarIcon = SpritePathHelper.GetAvatarSpritePath(PlayerModel.Instance.AvatarId);
            string frameIcon = SpritePathHelper.GetAvatarFrameSpritePath(PlayerModel.Instance.AvatarFrameId);
            rootGUI.ImgPlayerAvatar.SetSprite(avatarIcon);
            rootGUI.ImgPlayerAvatarFrame.SetSprite(frameIcon);
        }
    }
}