using System.Buffers.Binary;
using System.IO.Pipes;
using System.Net;
using System.Net.Sockets;
using Entity.Accounts;
using Fantasy;
using Fantasy.Network.Interface;
using Fantasy.PacketParser;
using LightProto;
using MongoDB.Bson;
using MongoDB.Driver;

internal sealed class AccountFlowChecks : IAsyncDisposable
{
    private const string DefaultConnectionString = "mongodb://127.0.0.1:27017/?serverSelectionTimeoutMS=3000&connectTimeoutMS=3000&socketTimeoutMS=5000";
    private const string SavedNickname = "持久化玩家";
    private readonly MongoClient _client;
    private readonly string _account = "checks_" + Guid.NewGuid().ToString("N")[..16];
    private long _playerId;

    public string DatabaseName { get; } = "fantasy_checks_" + Guid.NewGuid().ToString("N");
    public string ConnectionString { get; } = Environment.GetEnvironmentVariable("FANTASY_TEST_MONGO_URI")
        ?? DefaultConnectionString;

    public AccountFlowChecks()
    {
        _client = new MongoClient(ConnectionString);
    }

    public static async Task DropTestDatabaseAsync(string databaseName)
    {
        Check(databaseName.StartsWith("fantasy_checks_", StringComparison.Ordinal), "Only test databases may be removed");
        using var client = new MongoClient(Environment.GetEnvironmentVariable("FANTASY_TEST_MONGO_URI")
            ?? DefaultConnectionString);
        await client.DropDatabaseAsync(databaseName);
        Console.WriteLine("Test database removed.");
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (!DatabaseName.StartsWith("fantasy_checks_", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Refusing to drop a non-test database.");
            }
            await _client.DropDatabaseAsync(DatabaseName);
        }
        finally
        {
            _client.Dispose();
        }
    }

    public async Task CheckAsync(int port, bool isRestart)
    {
        using var rpc = new RpcClient(port);
        var unauthorized = await rpc.CallAsync<C2G_GetPlayer, G2C_GetPlayer>(new());
        Check(unauthorized.ErrorCode == AccountError.LoginRequired, "A new connection must authenticate");
        var accounts = _client.GetDatabase(DatabaseName).GetCollection<AccountDocument>("Accounts");
        var documents = _client.GetDatabase(DatabaseName).GetCollection<BsonDocument>("Accounts");
        if (isRestart)
        {
            foreach (bool isTestLogin in new[] { true, false })
            {
                var rejected = await rpc.CallAsync<C2G_Login, G2C_Login>(new()
                {
                    Account = _account, IsTestLogin = isTestLogin
                });
                Check(rejected.ErrorCode == AccountError.InvalidCredentials,
                    "Release refuses unverified account login regardless of the test flag");
            }
            string missingAccount = _account + "_release";
            var rejectedLogin = await rpc.CallAsync<C2G_Login, G2C_Login>(new()
            {
                Account = missingAccount, IsTestLogin = true
            });
            var rejectedCreate = await rpc.CallAsync<C2G_Register, G2C_Register>(new() { Account = missingAccount });
            Check(rejectedLogin.ErrorCode == AccountError.InvalidCredentials
                && rejectedCreate.ErrorCode == AccountError.InvalidCredentials
                && await accounts.CountDocumentsAsync(account => account.NormalizedAccount
                    == missingAccount.ToUpperInvariant()) == 0,
                "Release account-only requests cannot create accounts");
            var stored = await accounts.Find(account => account.Id == _playerId).SingleAsync();
            Check(stored.Nickname == SavedNickname && stored.Level == 1 && stored.Experience == 0,
                "The same player save survives server restart and password removal");
            var migrated = await documents.Find(Builders<BsonDocument>.Filter.Eq("_id", _playerId)).SingleAsync();
            CheckNoPasswordFields(migrated);
            Console.WriteLine("PASS: restart preserves player data, removes legacy password fields and refuses Release direct login");
            return;
        }

        var unverified = await rpc.CallAsync<C2G_Login, G2C_Login>(new() { Account = _account });
        Check(unverified.ErrorCode == AccountError.InvalidCredentials
            && await accounts.CountDocumentsAsync(account => account.NormalizedAccount == _account.ToUpperInvariant()) == 0,
            "An unverified non-editor login cannot create an account before SDK integration");
        var invalidLogin = await rpc.CallAsync<C2G_Login, G2C_Login>(new() { Account = "bad name", IsTestLogin = true });
        Check(invalidLogin.ErrorCode == AccountError.InvalidAccount, "Direct login validates the account");
        var invalidCreate = await rpc.CallAsync<C2G_Register, G2C_Register>(new() { Account = "bad name" });
        Check(invalidCreate.ErrorCode == AccountError.InvalidAccount, "Account creation validates the account");
        await CheckTestAccountCreationAsync(port);
        var login = await rpc.CallAsync<C2G_Login, G2C_Login>(new() { Account = _account, IsTestLogin = true });
        Check(login.ErrorCode == 0 && login.Player.PlayerId == _playerId && login.Player.Level == 1
            && login.Player.Experience == 0 && !string.IsNullOrEmpty(login.Token),
            "Account-only login returns the persisted initial player");

        var rejectedName = await rpc.CallAsync<C2G_UpdateNickname, G2C_UpdateNickname>(new() { Nickname = " " });
        Check(rejectedName.ErrorCode == AccountError.InvalidNickname, "Nickname validation rejects empty names");
        var updated = await rpc.CallAsync<C2G_UpdateNickname, G2C_UpdateNickname>(new() { Nickname = SavedNickname });
        Check(updated.ErrorCode == 0 && updated.Player.Nickname == SavedNickname, "Nickname updates return the saved profile");
        var loaded = await rpc.CallAsync<C2G_GetPlayer, G2C_GetPlayer>(new());
        Check(loaded.ErrorCode == 0 && loaded.Player.Nickname == SavedNickname, "Authenticated reads return the saved profile");

        using var other = new RpcClient(port);
        var denied = await other.CallAsync<C2G_UpdateNickname, G2C_UpdateNickname>(new() { Nickname = "unauthenticated" });
        Check(denied.ErrorCode == AccountError.LoginRequired, "Unauthenticated writes are refused");
        var recreated = await other.CallAsync<C2G_Register, G2C_Register>(new()
        {
            Account = " " + _account.ToUpperInvariant() + " "
        });
        Check(recreated.ErrorCode == 0 && recreated.PlayerId == _playerId,
            "Creating an existing normalized account returns its original identity");
        var restored = await other.CallAsync<C2G_Login, G2C_Login>(new()
        {
            Account = " " + _account.ToUpperInvariant() + " ", IsTestLogin = true
        });
        Check(restored.ErrorCode == 0 && restored.Player.PlayerId == _playerId && restored.Player.Nickname == SavedNickname,
            "Repeated login and creation preserve the saved profile");
        var storedProfile = await accounts.Find(account => account.Id == _playerId).SingleAsync();
        Check(storedProfile.Nickname == SavedNickname && storedProfile.Level == 1 && storedProfile.Experience == 0,
            "Acknowledged updates are persisted without resetting server-owned fields");

        string racedAccount = "race_" + Guid.NewGuid().ToString("N")[..16];
        using var first = new RpcClient(port);
        using var second = new RpcClient(port);
        var results = await Task.WhenAll(
            first.CallAsync<C2G_Register, G2C_Register>(new() { Account = racedAccount }),
            second.CallAsync<C2G_Register, G2C_Register>(new() { Account = racedAccount.ToUpperInvariant() }));
        Check(results.All(result => result.ErrorCode == 0 && result.PlayerId == results[0].PlayerId)
            && results[0].PlayerId != 0
            && await accounts.CountDocumentsAsync(account => account.NormalizedAccount == racedAccount.ToUpperInvariant()) == 1,
            "Concurrent account creation returns one persisted account to both callers");
        foreach (var document in await documents.Find(Builders<BsonDocument>.Filter.Empty).ToListAsync())
        {
            CheckNoPasswordFields(document);
        }

        // 模拟旧版本账号，下一次启动应仅清理密码字段而保留存档。
        await documents.UpdateOneAsync(Builders<BsonDocument>.Filter.Eq("_id", _playerId),
            Builders<BsonDocument>.Update.Set("PasswordSalt", new byte[16]).Set("PasswordHash", new byte[32])
                .Set("PasswordIterations", 600000));
        Console.WriteLine("PASS: account-only login, idempotent creation, authorization, atomic saves and unique accounts");
    }

    private async Task CheckTestAccountCreationAsync(int port)
    {
        using var first = new RpcClient(port);
        using var second = new RpcClient(port);
        var logins = await Task.WhenAll(
            first.CallAsync<C2G_Login, G2C_Login>(new() { Account = _account, IsTestLogin = true }),
            second.CallAsync<C2G_Login, G2C_Login>(new()
            {
                Account = " " + _account.ToUpperInvariant() + " ", IsTestLogin = true
            }));
        Check(logins.All(login => login.ErrorCode == 0), "Concurrent first logins succeed");
        _playerId = logins[0].Player.PlayerId;
        Check(logins.All(login => login.Player.PlayerId == _playerId && login.Player.Level == 1
            && login.Player.Experience == 0 && !string.IsNullOrEmpty(login.Token)) && _playerId != 0,
            "Concurrent first logins authenticate the same new player");
        var accounts = _client.GetDatabase(DatabaseName).GetCollection<AccountDocument>("Accounts");
        var stored = await accounts.Find(account => account.NormalizedAccount == _account.ToUpperInvariant()).SingleAsync();
        Check(stored.Id == _playerId && stored.Account.Equals(_account, StringComparison.OrdinalIgnoreCase)
            && stored.Nickname == stored.Account && stored.Level == 1 && stored.Experience == 0
            && stored.CreatedAtUtc != default && stored.UpdatedAtUtc != default,
            "First login persists one complete account before responding");
        Console.WriteLine("PASS: concurrent first Debug logins create and persist exactly one account without a password");
    }

    private static void CheckNoPasswordFields(BsonDocument document)
    {
        Check(!document.Names.Any(name => name.StartsWith("Password", StringComparison.Ordinal)),
            "Account documents do not contain password fields");
    }

    public async Task CheckPendingWriteShutdownAsync(int port, int processId)
    {
        string account = "shutdown_" + Guid.NewGuid().ToString("N")[..12];
        using var rpc = new RpcClient(port);
        Task<G2C_Register> pending = rpc.CallAsync<C2G_Register, G2C_Register>(new()
        {
            Account = account
        });
        await Task.Delay(20);
        using var pipe = new NamedPipeClientStream(".", $"Fantasy.Server.{processId}", PipeDirection.Out);
        await pipe.ConnectAsync(2000);
        G2C_Register response = await pending;
        Check(response.ErrorCode == 0, "An accepted registration completes during graceful shutdown");
        var accounts = _client.GetDatabase(DatabaseName).GetCollection<AccountDocument>("Accounts");
        Check(await accounts.CountDocumentsAsync(document => document.Id == response.PlayerId) == 1,
            "The in-flight registration is committed before shutdown completes");
        Console.WriteLine("PASS: graceful shutdown drains an in-flight account write");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class RpcClient : IDisposable
    {
        private readonly TcpClient _client;
        private uint _rpcId;

        public RpcClient(int port)
        {
            _client = new TcpClient();
            _client.Connect(IPAddress.Loopback, port);
        }

        public async Task<TResponse> CallAsync<TRequest, TResponse>(TRequest request)
            where TRequest : IRequest, IProtoParser<TRequest>
            where TResponse : IResponse, IProtoParser<TResponse>
        {
            using var body = new MemoryStream();
            Serializer.Serialize(body, request);
            byte[] packet = new byte[Packet.OuterPacketHeadLength + body.Length];
            BinaryPrimitives.WriteInt32LittleEndian(packet, body.Length == 0 ? -1 : (int)body.Length);
            BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(4), request.OpCode());
            BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(8), ++_rpcId);
            body.ToArray().CopyTo(packet, Packet.OuterPacketHeadLength);

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            NetworkStream stream = _client.GetStream();
            await stream.WriteAsync(packet, timeout.Token);
            byte[] header = new byte[Packet.OuterPacketHeadLength];
            await stream.ReadExactlyAsync(header, timeout.Token);
            Check(BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(8)) == _rpcId, "RPC response ID matches");
            int length = BinaryPrimitives.ReadInt32LittleEndian(header);
            Check(length is >= -1 and <= 1048560, "RPC response length is valid");
            byte[] responseBody = new byte[Math.Max(0, length)];
            await stream.ReadExactlyAsync(responseBody, timeout.Token);
            return Serializer.Deserialize<TResponse>(responseBody.AsSpan());
        }

        public void Dispose()
        {
            _client.Dispose();
        }
    }
}
