using cfg;

namespace Game.GamePlay.Model
{
    public static class ItemHelper
    {
        private const string QualityFramePrefix = "UI_Items_Frames/ItemFrame_Square_01_";

        public static string GetQualityFramePath(ItemQuality quality)
        {
            string color = quality switch
            {
                ItemQuality.Uncommon => "Green",
                ItemQuality.Rare => "Blue",
                ItemQuality.Epic => "Purple",
                ItemQuality.Legendary => "Yellow",
                _ => "Gray",
            };
            return QualityFramePrefix + color;
        }
    }
}
