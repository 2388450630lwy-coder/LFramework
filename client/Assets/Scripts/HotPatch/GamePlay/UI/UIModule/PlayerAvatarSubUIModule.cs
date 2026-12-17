using Game.Core;
using Game.Core.UI.Atlas;
using Game.Core.UI.Module;
using UnityEngine.UI;

namespace Game.GamePlay.UI
{
    public readonly struct PlayerAvatarShowData : IUIData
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

    public class PlayerAvatarSubUIModule : SubUIModule<PlayerAvatarGUI>
    {
        protected override void OnShow()
        {
            if (UIData is not PlayerAvatarShowData data)
                return;

            var config = ConfigDataManager.Instance;
            SetIcon(_rootGUI.ImgPlayerAvatar, config.TbAvatar.GetOrDefault(data.AvatarId)?.Icon);
            SetIcon(_rootGUI.ImgPlayerAvatarFrame, config.TbAvatarFrame.GetOrDefault(data.AvatarFrameId)?.Icon);
        }

        protected override void AddShowEventListener()
        {
            _rootGUI.BtnPlayerAvatar.SetClick(OnClickPlayerAvatar);
        }

        protected override void RemoveShowEventListener()
        {
            _rootGUI.BtnPlayerAvatar.RemoveClick(OnClickPlayerAvatar);
        }

        private void OnClickPlayerAvatar()
        {
            if (UIData is not PlayerAvatarShowData data)
                return;

            string guiName = data.Target == PlayerAvatarShowData.OpenTarget.PlayerProfileSettings
                ? UIModuleName.PLAYER_PROFILE_SETTINGS_MODULE : UIModuleName.PLAYER_PROFILE_MODULE;
            UIManager.Instance.Open(guiName);
        }

        private static void SetIcon(Image image, string path)
        {
            image.enabled = !string.IsNullOrEmpty(path);
            image.SetSprite(path);
        }
    }
}
