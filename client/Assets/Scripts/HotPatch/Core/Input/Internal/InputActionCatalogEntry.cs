namespace Game.Core.Internal
{
    internal readonly struct InputActionCatalogEntry
    {
        public InputContextId Context { get; }
        public string MapName { get; }
        public string ActionName { get; }
        public InputActionId ActionId { get; }

        public InputActionCatalogEntry(InputContextId context, string mapName, string actionName, InputActionId actionId)
        {
            Context = context;
            MapName = mapName;
            ActionName = actionName;
            ActionId = actionId;
        }
    }
}
