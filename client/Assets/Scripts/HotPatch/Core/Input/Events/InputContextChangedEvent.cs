namespace Game.Core
{
    public readonly struct InputContextChangedEvent
    {
        public InputContextId PreviousContext { get; }
        public InputContextId CurrentContext { get; }

        public InputContextChangedEvent(InputContextId previousContext, InputContextId currentContext)
        {
            PreviousContext = previousContext;
            CurrentContext = currentContext;
        }
    }
}
