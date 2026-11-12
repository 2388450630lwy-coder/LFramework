namespace Game.Core.Network
{
    public readonly struct NetworkStateChangedEvent
    {
        public NetworkConnectionState PreviousState { get; }
        public NetworkConnectionState CurrentState { get; }
        public NetworkStateChangeReason Reason { get; }

        public NetworkStateChangedEvent(NetworkConnectionState previousState, NetworkConnectionState currentState,
            NetworkStateChangeReason reason)
        {
            PreviousState = previousState;
            CurrentState = currentState;
            Reason = reason;
        }
    }

    public readonly struct ApplicationPausedChangedEvent
    {
        public bool IsPaused { get; }

        public ApplicationPausedChangedEvent(bool isPaused)
        {
            IsPaused = isPaused;
        }
    }
}
