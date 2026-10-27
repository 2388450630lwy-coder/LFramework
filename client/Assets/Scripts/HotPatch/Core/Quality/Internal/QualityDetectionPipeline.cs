using UnityEngine;

namespace Game.Core.Internal
{
    internal static class QualityDetectionPipeline
    {
        private const int DefaultMobileMaxTier = (int)QualityTier.VeryHigh;

        public static QualityTier DetectRecommendedTier(bool enableGpuWhitelist, int mobileMaxTier,
            out int matchedGpuProfileId)
        {
            QualityTier baseTier = DetectHardwareRecommendedTier();
            string deviceName = SystemInfo.graphicsDeviceName;
            QualityTier adjustedTier = QualityGpuMatcher.Apply(deviceName, baseTier, enableGpuWhitelist, out matchedGpuProfileId);

            if (Application.isMobilePlatform)
                adjustedTier = ClampMobileTier(adjustedTier, mobileMaxTier);

            return adjustedTier;
        }

        public static int GetDefaultMobileMaxTier()
        {
            return DefaultMobileMaxTier;
        }

        private static QualityTier DetectHardwareRecommendedTier()
        {
            int systemMemoryMb = SystemInfo.systemMemorySize;
            int graphicsMemoryMb = SystemInfo.graphicsMemorySize;
            int processorCount = SystemInfo.processorCount;

            if (Application.isMobilePlatform)
                return DetectMobileTier(systemMemoryMb, graphicsMemoryMb);

            return DetectDesktopTier(systemMemoryMb, graphicsMemoryMb, processorCount);
        }

        private static QualityTier DetectMobileTier(int systemMemoryMb, int graphicsMemoryMb)
        {
            if (systemMemoryMb <= 0)
                return QualityTier.Medium;

            bool vramKnown = graphicsMemoryMb > 0;
            if (systemMemoryMb < 2048 || vramKnown && graphicsMemoryMb < 512)
                return QualityTier.VeryLow;

            if (systemMemoryMb < 3072)
                return QualityTier.Low;

            if (systemMemoryMb < 4096)
                return QualityTier.Medium;

            if (systemMemoryMb < 6144)
                return QualityTier.High;

            return QualityTier.VeryHigh;
        }

        private static QualityTier DetectDesktopTier(int systemMemoryMb, int graphicsMemoryMb, int processorCount)
        {
            if (systemMemoryMb <= 0)
                return QualityTier.High;

            bool vramKnown = graphicsMemoryMb > 0;
            if (systemMemoryMb < 4096 || vramKnown && graphicsMemoryMb < 1024)
                return QualityTier.Low;

            if (systemMemoryMb < 8192 || processorCount < 4)
                return QualityTier.Medium;

            if (systemMemoryMb < 12288 || vramKnown && graphicsMemoryMb < 2048)
                return QualityTier.High;

            if (systemMemoryMb >= 16384 && vramKnown && graphicsMemoryMb >= 4096)
                return QualityTier.Ultra;

            return QualityTier.VeryHigh;
        }

        private static QualityTier ClampMobileTier(QualityTier tier, int mobileMaxTier)
        {
            int clampedMaxTier = Mathf.Clamp(mobileMaxTier, (int)QualityTier.VeryLow, (int)QualityTier.Ultra);
            if ((int)tier > clampedMaxTier)
                return (QualityTier)clampedMaxTier;

            return tier;
        }
    }
}
