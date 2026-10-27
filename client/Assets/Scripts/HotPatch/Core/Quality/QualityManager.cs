using System;
using cfg;
using Game.Core.Internal;
using Game.Logger;
using UnityEngine;

namespace Game.Core
{
    public sealed class QualityManager : GameSingleObject<QualityManager>
    {
        private const string PrefKeyTier = "Game.Quality.Tier";
        private const string PrefKeyAuto = "Game.Quality.Auto";
        private const string PrefKeyTargetFps = "Game.Quality.TargetFps";

        private const int DefaultTargetFrameRate = 60;
        private const bool DefaultAutoQuality = true;
        private const bool DefaultEnableGpuWhitelist = true;

        private QualityTier _currentTier;
        private bool _isAutoQuality;
        private bool _isConfigReady;
        private int _targetFrameRate;
        private int _matchedGpuProfileId;
        private bool _enableGpuWhitelist = DefaultEnableGpuWhitelist;
        private bool _applyExpensiveChanges = true;
        private int _mobileMaxTier = QualityDetectionPipeline.GetDefaultMobileMaxTier();

        public QualityTier CurrentTier => _currentTier;
        public int UnityQualityIndex => (int)_currentTier;
        public bool IsAutoQuality => _isAutoQuality;
        public bool IsConfigReady => _isConfigReady;
        public int TargetFrameRate => _targetFrameRate;

        public float RenderScale => QualityEngineApplier.GetActiveRenderScale();
        public float ShadowDistance => QualityEngineApplier.GetActiveShadowDistance();

        protected override void OnInit()
        {
            LoadPreferences();
            ApplyTier(_currentTier, broadcastChange: false);
        }

        protected override void OnUpdate()
        {
        }

        protected override void OnRelease()
        {
            SavePreferences();
        }

        public void Load(Action onComplete)
        {
            if (!ConfigDataManager.TryGetInstance(out ConfigDataManager configManager) || !configManager.IsLoaded)
            {
                GameLogger.LogError("QualityManager.Load failed, ConfigDataManager is not loaded.");
                onComplete?.Invoke();
                return;
            }

            RefreshFromConfig();
            onComplete?.Invoke();
        }

        public QualityTier DetectRecommendedTier()
        {
            return QualityDetectionPipeline.DetectRecommendedTier(_enableGpuWhitelist, _mobileMaxTier, out _);
        }

        public string GetTierDisplayName(QualityTier tier)
        {
            int index = Mathf.Clamp((int)tier, 0, QualitySettings.names.Length - 1);
            if (index >= 0 && index < QualitySettings.names.Length)
                return QualitySettings.names[index];

            return QualityProfileResolver.Resolve(tier).DisplayName;
        }

        public QualityTierInfo GetCurrentTierInfo()
        {
            QualityTierProfile profile = QualityProfileResolver.Resolve(_currentTier);
            return new QualityTierInfo
            {
                Tier = _currentTier,
                TierName = GetTierDisplayName(_currentTier),
                IsAutoQuality = _isAutoQuality,
                TargetFrameRate = _targetFrameRate,
                RenderScale = RenderScale,
                ShadowDistance = ShadowDistance,
                MsaaSampleCount = QualityEngineApplier.GetActiveMsaaSampleCount(),
                LodBias = profile.LodBias,
                ActiveUrpAssetName = QualityEngineApplier.GetActiveUrpAssetName(),
                MatchedGpuProfileId = _matchedGpuProfileId,
                GpuDeviceName = SystemInfo.graphicsDeviceName,
            };
        }

        public void SetAutoQuality(bool enabled, bool applyExpensiveChanges = true)
        {
            if (_isAutoQuality == enabled && !enabled)
                return;

            _isAutoQuality = enabled;
            _applyExpensiveChanges = applyExpensiveChanges;
            SavePreferences();

            if (!_isAutoQuality)
                return;

            QualityTier recommendedTier = DetectRecommendedTierInternal();
            ApplyTier(recommendedTier, broadcastChange: true);
        }

        public void ApplyAutoQuality(bool applyExpensiveChanges = true)
        {
            _isAutoQuality = true;
            _applyExpensiveChanges = applyExpensiveChanges;
            QualityTier recommendedTier = DetectRecommendedTierInternal();
            ApplyTier(recommendedTier, broadcastChange: true);
            SavePreferences();
        }

        public void SetQuality(QualityTier tier, bool applyExpensiveChanges = true)
        {
            _isAutoQuality = false;
            _applyExpensiveChanges = applyExpensiveChanges;
            ApplyTier(tier, broadcastChange: true);
            SavePreferences();
        }

        public void SetTargetFrameRate(int frameRate)
        {
            if (frameRate <= 0)
            {
                GameLogger.LogError($"QualityManager.SetTargetFrameRate failed, frameRate must be positive. Value={frameRate}");
                return;
            }

            if (_targetFrameRate == frameRate)
                return;

            _targetFrameRate = frameRate;
            Application.targetFrameRate = _targetFrameRate;
            SavePreferences();
            BroadcastQualityChanged(_currentTier);
        }

        public void SetRenderScale(float scale)
        {
            GameLogger.LogWarning($"QualityManager.SetRenderScale ignored. Render scale is tier-bound via URP_Asset_Tier*. Requested={scale:F2}. Use SetQuality instead.");
        }

        internal void RefreshFromConfig()
        {
            if (!ConfigDataManager.TryGetInstance(out ConfigDataManager configManager) || !configManager.IsLoaded)
                return;

            ApplyGlobalConfig(configManager.TbQualityGlobal);
            _isConfigReady = true;

            if (_isAutoQuality)
            {
                QualityTier recommendedTier = DetectRecommendedTierInternal();
                ApplyTier(recommendedTier, broadcastChange: true);
                return;
            }

            ApplyTier(_currentTier, broadcastChange: false);
        }

        private void ApplyGlobalConfig(TbQualityGlobal globalConfig)
        {
            if (globalConfig == null)
                return;

            _enableGpuWhitelist = globalConfig.EnableGpuWhitelist;
            _applyExpensiveChanges = globalConfig.ApplyExpensiveChanges;
            _mobileMaxTier = globalConfig.MobileMaxTier;

            if (!PlayerPrefs.HasKey(PrefKeyTargetFps) && globalConfig.DefaultTargetFps > 0)
                _targetFrameRate = globalConfig.DefaultTargetFps;

            if (!PlayerPrefs.HasKey(PrefKeyAuto))
                _isAutoQuality = globalConfig.AutoQualityDefault;
        }

        private void LoadPreferences()
        {
            _isAutoQuality = PlayerPrefs.GetInt(PrefKeyAuto, DefaultAutoQuality ? 1 : 0) == 1;
            _targetFrameRate = PlayerPrefs.GetInt(PrefKeyTargetFps, DefaultTargetFrameRate);
            _enableGpuWhitelist = DefaultEnableGpuWhitelist;
            _applyExpensiveChanges = true;

            if (_isAutoQuality)
            {
                _currentTier = DetectRecommendedTierInternal();
                return;
            }

            if (PlayerPrefs.HasKey(PrefKeyTier))
            {
                _currentTier = ClampTier((QualityTier)PlayerPrefs.GetInt(PrefKeyTier, (int)QualityTier.High));
                return;
            }

            _currentTier = ClampTier((QualityTier)QualitySettings.GetQualityLevel());
        }

        private void SavePreferences()
        {
            PlayerPrefs.SetInt(PrefKeyAuto, _isAutoQuality ? 1 : 0);
            PlayerPrefs.SetInt(PrefKeyTier, (int)_currentTier);
            PlayerPrefs.SetInt(PrefKeyTargetFps, _targetFrameRate);
            PlayerPrefs.Save();
        }

        private QualityTier DetectRecommendedTierInternal()
        {
            QualityTier tier = QualityDetectionPipeline.DetectRecommendedTier(
                _enableGpuWhitelist, _mobileMaxTier, out _matchedGpuProfileId);
            return ClampTier(tier);
        }

        private void ApplyTier(QualityTier tier, bool broadcastChange)
        {
            QualityTier previousTier = _currentTier;
            _currentTier = ClampTier(tier);

            QualityTierProfile profile = QualityProfileResolver.Resolve(_currentTier);
            profile.TargetFrameRate = _targetFrameRate;
            QualityEngineApplier.Apply(profile, _applyExpensiveChanges);
            Application.targetFrameRate = _targetFrameRate;

            if (!broadcastChange || previousTier == _currentTier)
                return;

            BroadcastQualityChanged(previousTier);
        }

        private void BroadcastQualityChanged(QualityTier previousTier)
        {
            if (!EventManager.TryGetInstance(out EventManager eventManager))
                return;

            eventManager.BroadcastEvent(new QualityChangedEvent(
                previousTier,
                _currentTier,
                _targetFrameRate,
                RenderScale,
                ShadowDistance,
                _isAutoQuality));
        }

        private static QualityTier ClampTier(QualityTier tier)
        {
            int value = Mathf.Clamp((int)tier, (int)QualityTier.VeryLow, (int)QualityTier.Ultra);
            return (QualityTier)value;
        }
    }
}
