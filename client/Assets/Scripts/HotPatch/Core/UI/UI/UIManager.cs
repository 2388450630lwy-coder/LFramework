using System;
using Game.Logger;
using Game.Core.UI.Atlas;
using Game.Core.UI.Module;
using Game.GamePlay.UI;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Core
{
    public sealed class UIManager : GameSingleObject<UIManager>
    {
        private const string UiRootInstanceName = "UIRoot";

        private GameObject _uiRootInstance;
        private ResourceComponent _resourceComponent;
        private bool _isReady;

        public bool IsReady
        {
            get { return _isReady; }
        }

        protected override void OnInit()
        {
            Load(null);
        }

        public void Load(Action onComplete)
        {
            if (_isReady)
            {
                onComplete?.Invoke();
                return;
            }

            if (!EnsureUiRoot())
            {
                GameLogger.LogError("UIManager.Load failed, UI root could not be created.", Channel.UI);
                onComplete?.Invoke();
                return;
            }

            UILayers.Instance.BindUiRoot(_uiRootInstance);
            UIModuleManager.Setup();
            UIModuleRegistry.RegisterAll();
            _resourceComponent = new ResourceComponent();
            _uiRootInstance.GetOrAddComponent<SpriteAtlasLoader>();
            _isReady = true;
            onComplete?.Invoke();
        }

        protected override void OnUpdate()
        {
        }

        protected override void OnRelease()
        {
            _resourceComponent?.Dispose();
            _resourceComponent = null;
            UIModuleManager.ClearPools();
            UIModuleManager.Dispose();
            UILayers.Instance.Unbind();
            UILayers.ResetInstance();

            if (_uiRootInstance != null)
            {
                if (ResourceManager.Instance != null)
                    ResourceManager.Instance.ReleaseInstance(_uiRootInstance);
                else
                    Object.Destroy(_uiRootInstance);

                _uiRootInstance = null;
            }

            _isReady = false;
        }

        public void RegisterModule(string moduleKey, Type moduleType, bool hideMainHud = false, UILayerType layer = UILayerType.Middle)
        {
            UIModuleManager.RegisterModule(moduleKey, moduleType, hideMainHud, layer);
        }

        public bool IsModuleRegistered(string moduleKey)
        {
            return UIModuleManager.IsRegistered(moduleKey);
        }

        public IUIModule Open(string moduleKey, bool isClearActivates = false)
        {
            if (!EnsureOperational(nameof(Open)))
                return null;

            return UIModuleManager.Open(moduleKey, isClearActivates);
        }

        public IUIModule Open<TData>(string moduleKey, TData data, bool isClearActivates = false)
        {
            if (!EnsureOperational(nameof(Open)))
                return null;

            return UIModuleManager.Open(moduleKey, data, isClearActivates);
        }

        public IUIModule OpenAbove(string moduleKey, UILayerType? layer = null)
        {
            if (!EnsureOperational(nameof(OpenAbove)))
                return null;

            return UIModuleManager.OpenAbove(moduleKey, layer);
        }

        public IUIModule OpenAbove<TData>(string moduleKey, TData data, UILayerType? layer = null)
        {
            if (!EnsureOperational(nameof(OpenAbove)))
                return null;

            return UIModuleManager.OpenAbove(moduleKey, data, layer);
        }

        public void OpenScene(string moduleKey, bool closeToPool = true)
        {
            if (!EnsureOperational(nameof(OpenScene)))
                return;

            UIModuleManager.OpenSceneUIModule(moduleKey, closeToPool);
        }

        public void OpenScene<TData>(string moduleKey, TData data, bool closeToPool = true)
        {
            if (!EnsureOperational(nameof(OpenScene)))
                return;

            UIModuleManager.OpenSceneUIModule(moduleKey, data, closeToPool);
        }

        public IUIModule OpenFree(string moduleKey, UILayerType layer = UILayerType.Popup)
        {
            if (!EnsureOperational(nameof(OpenFree)))
                return null;

            return UIModuleManager.OpenFreeUIModule(moduleKey, layer);
        }

        public IUIModule OpenFree<TData>(string moduleKey, TData data, UILayerType layer = UILayerType.Popup)
        {
            if (!EnsureOperational(nameof(OpenFree)))
                return null;

            return UIModuleManager.OpenFreeUIModule(moduleKey, data, layer);
        }

        public void Close(string moduleKey)
        {
            if (!EnsureOperational(nameof(Close)))
                return;

            UIModuleManager.Close(moduleKey);
        }

        public void CloseAll()
        {
            if (!EnsureOperational(nameof(CloseAll)))
                return;

            UIModuleManager.CloseAll();
        }

        public void CloseScene(string moduleKey)
        {
            if (!EnsureOperational(nameof(CloseScene)))
                return;

            UIModuleManager.CloseSceneUIModule(moduleKey);
        }

        public void CloseFree(string moduleKey)
        {
            if (!EnsureOperational(nameof(CloseFree)))
                return;

            UIModuleManager.CloseFreeUIModule(moduleKey);
        }

        public bool IsShowing(string moduleKey)
        {
            return UIModuleManager.IsOpen(moduleKey);
        }

        public bool IsSceneShowing(string moduleKey)
        {
            return UIModuleManager.IsOpenSceneUIModule(moduleKey);
        }

        public bool IsFreeShowing(string moduleKey)
        {
            return UIModuleManager.IsOpenFreeUIModule(moduleKey);
        }

        public Transform GetLayer(UILayerType layer)
        {
            return UILayers.Instance.GetLayer(layer);
        }

        public void SetMainHudModuleKeys(params string[] moduleKeys)
        {
            UIModuleManager.SetMainHudModuleKeys(moduleKeys);
        }

        private bool EnsureOperational(string operation)
        {
            if (_isReady)
                return true;

            GameLogger.LogError($"UIManager.{operation} skipped, UI root is not ready.", Channel.UI);
            return false;
        }

        private bool EnsureUiRoot()
        {
            if (_uiRootInstance != null)
                return true;

            if (ResourceManager.Instance == null)
            {
                GameLogger.LogError("UIManager failed to create UI root, ResourceManager is not ready.", Channel.UI);
                return false;
            }

            string uiRootLocation = BasicResPath.GetUIRootPath();
            _uiRootInstance = ResourceManager.Instance.InstantiateSync(uiRootLocation);
            if (_uiRootInstance == null)
            {
                GameLogger.LogError($"UIManager failed to instantiate UI root. Location={uiRootLocation}", Channel.UI);
                return false;
            }

            _uiRootInstance.name = UiRootInstanceName;
            Object.DontDestroyOnLoad(_uiRootInstance);
            return true;
        }
    }
}
