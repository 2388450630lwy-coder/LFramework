namespace Game.Core.Network
{
    public enum NetworkConnectionState
    {
        Uninitialized,
        Initializing,
        Disconnected,
        Connecting,
        Connected,
        Disposed
    }

    public enum NetworkStateChangeReason
    {
        InitializationStarted,
        Initialized,
        InitializationFailed,
        ConnectionStarted,
        Connected,
        ConnectionFailed,
        ConnectionLost,
        ManualDisconnect,
        ApplicationPaused,
        Shutdown
    }
}
