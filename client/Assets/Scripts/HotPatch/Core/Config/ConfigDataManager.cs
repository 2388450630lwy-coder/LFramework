using System;
using System.Collections.Generic;
using cfg;
using Game.Logger;
using Luban.SimpleJSON;
using UnityEngine;
using YooAsset;

namespace Game.Core
{
    public sealed partial class ConfigDataManager : GameSingleObject<ConfigDataManager>
    {
        private const string TablePackageName = "Table";

        private Tables _tables;
        private readonly List<AssetHandle> _assetHandles = new();

        public bool IsLoaded => _tables != null;

        protected override void OnInit()
        {
        }

        protected override void OnUpdate()
        {
        }

        public void Load(Action onComplete)
        {
            if (IsLoaded)
            {
                onComplete?.Invoke();
                return;
            }

            try
            {
                var tables = new Tables(LoadTableJson);
                GlobalData.Initialize(tables.TbGlobalData);
                _tables = tables;
                GameLogger.Log($"ConfigDataManager loaded. TbItem={_tables.TbItem.DataList.Count}, TbReward={_tables.TbReward.DataList.Count}, "
                    + $"TbQualityTier={_tables.TbQualityTier.DataList.Count}, TbGpuProfile={_tables.TbGpuProfile.DataList.Count}");
                BroadcastConfigLoadedEvent();
            }
            catch (Exception ex)
            {
                GameLogger.LogError($"ConfigDataManager load failed: {ex}");
            }

            onComplete?.Invoke();
        }

        private JSONNode LoadTableJson(string fileName)
        {
            var package = YooAssets.GetPackage(TablePackageName);
            if (package == null)
                throw new InvalidOperationException($"YooAsset package not found: {TablePackageName}");

            var handle = package.LoadAssetSync<TextAsset>(fileName);
            if (handle == null || handle.Status != EOperationStatus.Succeed)
                throw new InvalidOperationException($"Failed to load table asset: {fileName}, error: {handle?.LastError}");

            _assetHandles.Add(handle);

            var textAsset = handle.AssetObject as TextAsset;
            if (textAsset == null)
                throw new InvalidOperationException($"Asset is not TextAsset: {fileName}");

            return JSON.Parse(textAsset.text);
        }

        protected override void OnRelease()
        {
            GlobalData.Reset();
            _tables = null;

            foreach (var handle in _assetHandles)
                handle?.Release();

            _assetHandles.Clear();
        }

        private void BroadcastConfigLoadedEvent()
        {

            EventManager.Instance.BroadcastEvent(new ConfigLoadedEvent(_tables.TbItem.DataList.Count, _tables.TbReward.DataList.Count));
            EventManager.Instance.BroadcastEvent(GameEventId.ConfigLoadComplete);
        }
    }
}
