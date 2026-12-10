using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;
using Game.Core.UI.Navigation;

namespace Game.Core
{
    public sealed partial class UIManager
    {
        public void RegisterModule<TModule>(string guiName, UILayerType layer, UIInstanceMode instanceMode = UIInstanceMode.Singleton,
            UINavigationMode navigationMode = UINavigationMode.Push, UICoverMode coverMode = UICoverMode.None) where TModule : IUIModule
        {
            var route = new UIRoute(guiName, typeof(TModule), layer, instanceMode, navigationMode, coverMode);
            _router.Register(route);
        }

        public void Open(string guiName, UINavigationMode? mode = null, long? returnEntryId = null)
        {
            OpenAsync(guiName, mode, returnEntryId).Forget();
        }

        public void Open<TData>(string guiName, TData data, UINavigationMode? mode = null, long? returnEntryId = null)
        {
            OpenAsync(guiName, data, mode, returnEntryId).Forget();
        }

        public UniTask<IUIModule> OpenAsync(string guiName, UINavigationMode? mode = null, long? returnEntryId = null)
        {
            return _router.NavigateAsync(guiName, mode, returnEntryId);
        }

        public UniTask<IUIModule> OpenAsync<TData>(string guiName, TData data, UINavigationMode? mode = null, long? returnEntryId = null)
        {
            return _router.NavigateAsync(guiName, data, mode, returnEntryId);
        }

        public void Close(string guiName, bool shouldPlayExitAnim = true)
        {
            CloseAsync(guiName, shouldPlayExitAnim).Forget();
        }

        public void Close(IUIModule module, bool shouldPlayExitAnim = true)
        {
            CloseAsync(module, shouldPlayExitAnim).Forget();
        }

        public UniTask<bool> CloseAsync(string guiName, bool shouldPlayExitAnim = true)
        {
            return _router.CloseAsync(guiName, shouldPlayExitAnim);
        }

        public UniTask<bool> CloseAsync(IUIModule module, bool shouldPlayExitAnim = true)
        {
            return _router.CloseAsync(module, shouldPlayExitAnim);
        }

        public void CloseAll(bool shouldIncludeFree = false)
        {
            CloseAllAsync(shouldIncludeFree).Forget();
        }

        public void CloseAll(string guiName)
        {
            CloseAllAsync(guiName).Forget();
        }

        public UniTask<bool> CloseAllAsync(bool shouldIncludeFree = false)
        {
            return _router.CloseAllAsync(shouldIncludeFree);
        }

        public UniTask<bool> CloseAllAsync(string guiName)
        {
            return _router.CloseAllAsync(guiName);
        }

        public Action CreateCloseCallback(IUIModule module)
        {
            return _router.CreateCloseCallback(module);
        }

        public bool IsShowing(string guiName)
        {
            return _router.IsShowing(guiName);
        }

        internal IEnumerable<IUIModule> EnumerateVisibleModules()
        {
            return _router.EnumerateVisibleModules();
        }

    }
}
