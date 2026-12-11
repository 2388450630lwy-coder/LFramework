using System;

namespace Game.Core.UI.Navigation
{
    internal sealed class UIModuleRegistration
    {
        public string GUIName { get; }
        public Type ModuleType { get; }
        public UILayerType Layer { get; }
        public UIInstanceMode InstanceMode { get; }
        public UINavigationMode NavigationMode { get; }
        public UICoverMode CoverMode { get; }

        public UIModuleRegistration(string guiName, Type moduleType, UILayerType layer, UIInstanceMode instanceMode = UIInstanceMode.Singleton,
            UINavigationMode navigationMode = UINavigationMode.Push, UICoverMode coverMode = UICoverMode.None)
        {
            GUIName = guiName;
            ModuleType = moduleType;
            Layer = layer;
            InstanceMode = instanceMode;
            NavigationMode = navigationMode;
            CoverMode = coverMode;
        }
    }
}
