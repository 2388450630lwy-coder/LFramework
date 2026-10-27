using System;

namespace Game.Editor.UI.Gui
{
    internal sealed class GuiPrefabBinding
    {
        public string FieldName { get; set; }
        public string ComponentTag { get; set; }
        public Type ComponentType { get; set; }
        public string HierarchyPath { get; set; }
        public string GameObjectName { get; set; }
    }
}
