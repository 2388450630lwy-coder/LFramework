using System;

namespace Game.Core.UI.Navigation
{
    internal sealed class UIModuleRegistration
    {
        public string GUIName { get; }
        public Type ModuleType { get; }
        public UILayerType Layer { get; }
        public bool IsSingleton { get; }
        public UINavigationMode NavigationMode { get; }
        public UICoverMode CoverMode { get; }

        public UIModuleRegistration(string guiName, Type moduleType, UILayerType layer,
            UIInstanceMode instanceMode, UINavigationMode navigationMode, UICoverMode coverMode)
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
