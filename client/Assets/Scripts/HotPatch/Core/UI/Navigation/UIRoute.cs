using System;

namespace Game.Core.UI.Navigation
{
    internal sealed class UIRoute
    {
        public string Id { get; }
        public Type ModuleType { get; }
        public UILayerType Layer { get; }
        public UIInstanceMode InstanceMode { get; }
        public UINavigationMode DefaultMode { get; }
        public UICoverMode CoverMode { get; }
        public bool CanBack { get; }
        public bool AcceptsInput { get; }

        public UIRoute(string id, Type moduleType, UILayerType layer, UIInstanceMode instanceMode,
            UINavigationMode defaultMode, UICoverMode coverMode, bool canBack, bool acceptsInput = true)
        {
            Id = id;
            ModuleType = moduleType;
            Layer = layer;
            InstanceMode = instanceMode;
            DefaultMode = defaultMode;
            CoverMode = coverMode;
            CanBack = canBack;
            AcceptsInput = acceptsInput;
        }
    }
}
