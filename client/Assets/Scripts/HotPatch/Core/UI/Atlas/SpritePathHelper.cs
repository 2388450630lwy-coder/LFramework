using System.Globalization;
using Game.Core;
using Game.Logger;

namespace Game.Core.UI.Atlas
{
    public static class SpritePathHelper
    {
        public static string GetAvatarSpritePath(string spriteName)
        {
            return FormatSpritePath(GlobalData.AvatarIconPathFormat, spriteName);
        }

        public static string GetAvatarFrameSpritePath(string spriteName)
        {
            return FormatSpritePath(GlobalData.AvatarFrameIconPathFormat, spriteName);
        }

        public static string GetAvatarSpritePath(int avatarId)
        {
            if (avatarId == 0)
                return null;

            return GetAvatarSpritePath(ConfigDataManager.Instance.TbAvatar.GetOrDefault(avatarId)?.Icon);
        }

        public static string GetAvatarFrameSpritePath(int avatarFrameId)
        {
            if (avatarFrameId == 0)
                return null;

            return GetAvatarFrameSpritePath(ConfigDataManager.Instance.TbAvatarFrame.GetOrDefault(avatarFrameId)?.Icon);
        }

        private static string FormatSpritePath(string pathFormat, string spriteName)
        {
            if (string.IsNullOrEmpty(spriteName))
                return null;

            if (string.IsNullOrEmpty(pathFormat))
            {
                GameLogger.LogError("SpritePathHelper.FormatSpritePath GlobalData sprite path format is empty.", Channel.UI);
                return null;
            }

            return string.Format(CultureInfo.InvariantCulture, pathFormat, spriteName);
        }
    }
}
