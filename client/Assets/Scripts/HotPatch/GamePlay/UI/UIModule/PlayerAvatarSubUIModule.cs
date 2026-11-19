using Game.Core;
using Game.Core.UI.Atlas;
using Game.Core.UI.Module;
using Game.GamePlay.Model;

namespace Game.GamePlay.UI
{
    public enum PlayerAvatarOpenTarget
    {
        PlayerProfile,
        PlayerProfileSettings,
    }

    public class PlayerAvatarSubUIModule : SubUIModule<PlayerAvatarGUI, PlayerAvatarOpenTarget>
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
            string moduleName = ShowData == PlayerAvatarOpenTarget.PlayerProfileSettings
                ? UIModuleName.PLAYER_PROFILE_SETTINGS_MODULE : UIModuleName.PLAYER_PROFILE_MODULE;
            UIManager.Instance.OpenAbove(moduleName);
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