using System;
using System.Collections.Generic;
using Game.Core.UI.Module;

namespace Game.Core.UI.Navigation
{
    /// <summary>
    /// 同名页面共享的配置和实例状态。ActiveSingleton 在加载前占用，挂起时保留，关闭或打开失败时释放。
    /// </summary>
    internal sealed class UIModuleRegistration
    {
        public string GUIName { get; }
        public Type ModuleType { get; }
        public UILayerType Layer { get; }
        public bool IsSingleton { get; }
        public UINavigationEntry ActiveSingleton { get; set; }
        public List<IUIModule> IdleModules { get; } = new();
        public UINavigationMode NavigationMode { get; }
        public UICoverMode CoverMode { get; }

        public UIModuleRegistration(string guiName, Type moduleType, UILayerType layer, UIInstanceMode instanceMode = UIInstanceMode.Singleton,
            UINavigationMode navigationMode = UINavigationMode.Push, UICoverMode coverMode = UICoverMode.None)
        {
            GUIName = guiName;
            ModuleType = moduleType;
            Layer = layer;
            IsSingleton = instanceMode == UIInstanceMode.Singleton;
            NavigationMode = navigationMode;
            CoverMode = coverMode;
        }
    }
}
