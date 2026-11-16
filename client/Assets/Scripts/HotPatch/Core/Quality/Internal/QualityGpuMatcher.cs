using System.Collections.Generic;
using System.Text.RegularExpressions;
using cfg;

namespace Game.Core.Internal
{
    internal readonly struct QualityGpuProfileRule
    {
        public int Id { get; }
        public int Priority { get; }
        public QualityGpuMatchType MatchType { get; }
        public string Pattern { get; }
        public QualityGpuVendor Vendor { get; }
        public int TierOffset { get; }
        public int TierCap { get; }
        public int TierFloor { get; }
        public int ForceTier { get; }

        public QualityGpuProfileRule(int id, int priority, QualityGpuMatchType matchType, string pattern,
            QualityGpuVendor vendor, int tierOffset, int tierCap, int tierFloor, int forceTier)
        {
            Id = id;
            Priority = priority;
            MatchType = matchType;
            Pattern = pattern;
            Vendor = vendor;
            TierOffset = tierOffset;
            TierCap = tierCap;
            TierFloor = tierFloor;
            ForceTier = forceTier;
        }
    }

    internal static class QualityGpuMatcher
    {
        private static readonly QualityGpuProfileRule[] FallbackRules =
        {
            new QualityGpuProfileRule(1001, 100, QualityGpuMatchType.Contains, "Adreno (TM) 6", QualityGpuVendor.Adreno, 0, 4, -1, -1),
            new QualityGpuProfileRule(1002, 90, QualityGpuMatchType.Contains, "Adreno (TM) 5", QualityGpuVendor.Adreno, -1, 3, -1, -1),
            new QualityGpuProfileRule(2001, 100, QualityGpuMatchType.Contains, "Mali-G7", QualityGpuVendor.Mali, 0, 4, -1, -1),
            new QualityGpuProfileRule(2002, 90, QualityGpuMatchType.Contains, "Mali-G5", QualityGpuVendor.Mali, -1, 2, -1, -1),
            new QualityGpuProfileRule(3001, 100, QualityGpuMatchType.Contains, "Apple A1", QualityGpuVendor.Apple, 0, 4, -1, -1),
            new QualityGpuProfileRule(3002, 80, QualityGpuMatchType.Contains, "Apple A", QualityGpuVendor.Apple, -1, 3, -1, -1),
            new QualityGpuProfileRule(4001, 100, QualityGpuMatchType.Contains, "RTX 40", QualityGpuVendor.NVIDIA, 1, 5, -1, -1),
            new QualityGpuProfileRule(4002, 90, QualityGpuMatchType.Contains, "RTX 30", QualityGpuVendor.NVIDIA, 0, 5, -1, -1),
            new QualityGpuProfileRule(4003, 80, QualityGpuMatchType.Contains, "GTX 10", QualityGpuVendor.NVIDIA, -1, 4, -1, -1),
            new QualityGpuProfileRule(6001, 70, QualityGpuMatchType.Contains, "Intel", QualityGpuVendor.Intel, -1, 2, -1, -1),
        };

        public static QualityTier Apply(string graphicsDeviceName, QualityTier baseTier, bool enableWhitelist,
            out int matchedProfileId)
        {
            matchedProfileId = -1;
            if (!enableWhitelist || string.IsNullOrEmpty(graphicsDeviceName))
                return baseTier;

            string deviceName = graphicsDeviceName.ToLowerInvariant();
            IReadOnlyList<QualityGpuProfileRule> rules = GetActiveRules();
            QualityGpuProfileRule matchedRule = default;
            bool hasMatch = false;

            for (int i = 0; i < rules.Count; i++)
            {
                QualityGpuProfileRule rule = rules[i];
                if (!MatchesVendor(deviceName, rule.Vendor))
                    continue;

                if (!IsPatternMatch(deviceName, rule))
                    continue;

                if (!hasMatch || rule.Priority > matchedRule.Priority)
                {
                    matchedRule = rule;
                    hasMatch = true;
                }
            }

            if (!hasMatch)
                return baseTier;

            matchedProfileId = matchedRule.Id;
            return ApplyRule(baseTier, matchedRule);
        }

        private static IReadOnlyList<QualityGpuProfileRule> GetActiveRules()
        {
            if (ConfigDataManager.Instance != null && ConfigDataManager.Instance.IsLoaded
                && ConfigDataManager.Instance.TbGpuProfile != null
                && ConfigDataManager.Instance.TbGpuProfile.DataList.Count > 0)
            {
                return BuildRulesFromConfig(ConfigDataManager.Instance.TbGpuProfile.DataList);
            }

            return FallbackRules;
        }

        private static IReadOnlyList<QualityGpuProfileRule> BuildRulesFromConfig(IReadOnlyList<GpuProfile> profiles)
        {
            var rules = new QualityGpuProfileRule[profiles.Count];
            for (int i = 0; i < profiles.Count; i++)
            {
                GpuProfile profile = profiles[i];
                rules[i] = new QualityGpuProfileRule(
                    profile.Id,
                    profile.Priority,
                    profile.MatchType,
                    profile.MatchPattern,
                    profile.Vendor,
                    profile.TierOffset,
                    profile.TierCap,
                    profile.TierFloor,
                    profile.ForceTier);
            }

            return rules;
        }

        private static bool MatchesVendor(string deviceNameLower, QualityGpuVendor vendor)
        {
            switch (vendor)
            {
                case QualityGpuVendor.Other:
                    return true;
                case QualityGpuVendor.Adreno:
                    return deviceNameLower.Contains("adreno");
                case QualityGpuVendor.Mali:
                    return deviceNameLower.Contains("mali");
                case QualityGpuVendor.Apple:
                    return deviceNameLower.Contains("apple");
                case QualityGpuVendor.NVIDIA:
                    return deviceNameLower.Contains("nvidia")
                        || deviceNameLower.Contains("geforce")
                        || deviceNameLower.Contains("rtx")
                        || deviceNameLower.Contains("gtx");
                case QualityGpuVendor.AMD:
                    return deviceNameLower.Contains("amd") || deviceNameLower.Contains("radeon");
                case QualityGpuVendor.Intel:
                    return deviceNameLower.Contains("intel");
                default:
                    return true;
            }
        }

        private static bool IsPatternMatch(string deviceNameLower, QualityGpuProfileRule rule)
        {
            if (string.IsNullOrEmpty(rule.Pattern))
                return false;

            string patternLower = rule.Pattern.ToLowerInvariant();
            switch (rule.MatchType)
            {
                case QualityGpuMatchType.StartsWith:
                    return deviceNameLower.StartsWith(patternLower);
                case QualityGpuMatchType.Regex:
                    return Regex.IsMatch(deviceNameLower, rule.Pattern, RegexOptions.IgnoreCase);
                default:
                    return deviceNameLower.Contains(patternLower);
            }
        }

        private static QualityTier ApplyRule(QualityTier baseTier, QualityGpuProfileRule rule)
        {
            int tierValue;
            if (rule.ForceTier >= 0)
            {
                tierValue = rule.ForceTier;
            }
            else
            {
                tierValue = (int)baseTier + rule.TierOffset;
            }

            if (rule.TierFloor >= 0)
                tierValue = System.Math.Max(tierValue, rule.TierFloor);

            if (rule.TierCap >= 0)
                tierValue = System.Math.Min(tierValue, rule.TierCap);

            return ClampTier(tierValue);
        }

        private static QualityTier ClampTier(int tierValue)
        {
            if (tierValue <= (int)QualityTier.VeryLow)
                return QualityTier.VeryLow;

            if (tierValue >= (int)QualityTier.Ultra)
                return QualityTier.Ultra;

            return (QualityTier)tierValue;
        }
    }
}
