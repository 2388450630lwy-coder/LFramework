using Game.Core;
using Game.Core.UI.Atlas;
using Game.Core.UI.Module;
using UnityEngine.UI;

namespace Game.GamePlay.UI
{
    public readonly struct PlayerAvatarShowData
    {
        public enum OpenTarget
        {
            PlayerProfile,
            PlayerProfileSettings,
        }

        public OpenTarget Target { get; }
        public int AvatarId { get; }
        public int AvatarFrameId { get; }

        public PlayerAvatarShowData(OpenTarget openTarget, int avatarId, int avatarFrameId)
        {
            Target = openTarget;
            AvatarId = avatarId;
            AvatarFrameId = avatarFrameId;
        }
    }

    public class PlayerAvatarSubUIModule : SubUIModule<PlayerAvatarGUI>, IShowHandler<PlayerAvatarShowData>
    {
        private PlayerAvatarShowData _showData;

        protected override void OnInit()
        {
        }

        protected override void OnDispose()
        {
        }
        protected override void OnHide()
        {
            _showData = default;
        }

        protected override void AddShowEventListener()
        {
            rootGUI.BtnPlayerAvatar.SetClick(OnClickPlayerAvatar);
        }

        protected override void RemoveShowEventListener()
        {
            rootGUI.BtnPlayerAvatar.RemoveClick(OnClickPlayerAvatar);
        }

        void IShowHandler<PlayerAvatarShowData>.OnShowData(PlayerAvatarShowData showData)
        {
            _showData = showData;
            RefreshAppearance();
        }

        private void OnClickPlayerAvatar()
        {
            string moduleName = _showData.Target == PlayerAvatarShowData.OpenTarget.PlayerProfileSettings
                ? UIModuleName.PLAYER_PROFILE_SETTINGS_MODULE : UIModuleName.PLAYER_PROFILE_MODULE;
            UIManager.Instance.OpenAbove(moduleName);
        }

        private void RefreshAppearance()
        {
            if (rootGUI == null)
                return;

            var config = ConfigDataManager.Instance;
            SetIcon(rootGUI.ImgPlayerAvatar, config.TbAvatar.GetOrDefault(_showData.AvatarId)?.Icon);
            SetIcon(rootGUI.ImgPlayerAvatarFrame, config.TbAvatarFrame.GetOrDefault(_showData.AvatarFrameId)?.Icon);
        }

        private static void SetIcon(Image image, string path)
        {
            image.enabled = !string.IsNullOrEmpty(path);
            image.SetSprite(path);
        }

        
    }
}
