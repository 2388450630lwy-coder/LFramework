using System;

namespace Game.Core.Network
{
    public sealed class NetworkGateSettings
    {
        public const string DefaultHost = "127.0.0.1";
        public const int DefaultPort = 20000;
        public const string DefaultRemoteAddress = "127.0.0.1:20000";
        public const int ConnectTimeoutMs = 5000;

        public string RemoteAddress { get; }
        public int ConnectionTimeoutMs { get; }
        public int RpcTimeoutSeconds { get; }
        public int HeartbeatIntervalMs { get; }
        public int HeartbeatTimeoutMs { get; }
        public int HeartbeatCheckIntervalMs { get; }
        public bool ProtocolLogging { get; }

        public NetworkGateSettings(string remoteAddress = DefaultRemoteAddress, int connectTimeoutMs = ConnectTimeoutMs,
            int rpcTimeoutSeconds = RpcCaller.DefaultTimeoutSeconds, int heartbeatIntervalMs = 2000,
            int heartbeatTimeoutMs = 5000, int heartbeatCheckIntervalMs = 1000, bool protocolLogging = false)
        {
            RemoteAddress = remoteAddress;
            ConnectionTimeoutMs = connectTimeoutMs;
            RpcTimeoutSeconds = rpcTimeoutSeconds;
            HeartbeatIntervalMs = heartbeatIntervalMs;
            HeartbeatTimeoutMs = heartbeatTimeoutMs;
            HeartbeatCheckIntervalMs = heartbeatCheckIntervalMs;
            ProtocolLogging = protocolLogging;
        }

        internal void Validate()
        {
            if (string.IsNullOrWhiteSpace(RemoteAddress)
                || !Uri.TryCreate("tcp://" + RemoteAddress, UriKind.Absolute, out Uri address)
                || string.IsNullOrEmpty(address.Host) || address.Port <= 0 || address.Port > ushort.MaxValue
                || RemoteAddress.IndexOf('/') >= 0 || RemoteAddress.IndexOf('\\') >= 0
                || !string.IsNullOrEmpty(address.UserInfo)
                || !string.IsNullOrEmpty(address.Query) || !string.IsNullOrEmpty(address.Fragment))
                throw new ArgumentException("Expected a host:port or [IPv6]:port address.", nameof(RemoteAddress));

            if (ConnectionTimeoutMs <= 0 || RpcTimeoutSeconds <= 0 || HeartbeatIntervalMs <= 0
                || HeartbeatTimeoutMs <= 0 || HeartbeatCheckIntervalMs <= 0
                || (long)HeartbeatIntervalMs + HeartbeatTimeoutMs > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(NetworkGateSettings), "Network timeouts must be positive.");
        }
    }
}
