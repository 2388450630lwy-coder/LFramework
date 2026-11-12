namespace Game.Core.Network
{
    public readonly struct NetworkSnapshot
    {
        public NetworkConnectionState State { get; }
        public bool IsPaused { get; }
        public string RemoteAddress { get; }
        public long SessionId { get; }
        public int PendingCount { get; }
        public long SuccessCount { get; }
        public long BusinessFailureCount { get; }
        public long TimeoutCount { get; }
        public long CancellationCount { get; }
        // Fantasy 的平滑半 RTT，不是完整往返时间。
        public int? PingMilliseconds { get; }

        internal NetworkSnapshot(NetworkConnectionState state, bool isPaused, string remoteAddress, long sessionId,
            RpcCaller caller, int? pingMilliseconds)
        {
            State = state;
            IsPaused = isPaused;
            RemoteAddress = remoteAddress;
            SessionId = sessionId;
            PendingCount = caller?.PendingCount ?? 0;
            SuccessCount = caller?.SuccessCount ?? 0;
            BusinessFailureCount = caller?.BusinessFailureCount ?? 0;
            TimeoutCount = caller?.TimeoutCount ?? 0;
            CancellationCount = caller?.CancellationCount ?? 0;
            PingMilliseconds = pingMilliseconds;
        }
    }
}
