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
    private const string Password = "Checks-password-123";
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
        if (isRestart)
        {
            var testLogin = await rpc.CallAsync<C2G_Login, G2C_Login>(new()
            {
                Account = _account, Password = Password, IsTestLogin = true
            });
            Check(testLogin.ErrorCode == AccountError.InvalidCredentials,
                "Release builds refuse passwordless test login even with a valid password");
            var restored = await rpc.CallAsync<C2G_Login, G2C_Login>(new() { Account = _account, Password = Password });
            Check(restored.ErrorCode == 0 && restored.Player.PlayerId == _playerId
                && restored.Player.Nickname == SavedNickname && restored.Player.Level == 1,
                "Login restores the same player after server restart");
            Console.WriteLine("PASS: account, password and player save survive server restart");
            return;
        }

        var missing = await rpc.CallAsync<C2G_Login, G2C_Login>(new() { Account = _account, Password = Password });
        Check(missing.ErrorCode == AccountError.InvalidCredentials, "Login does not implicitly register an account");
        var missingTest = await rpc.CallAsync<C2G_Login, G2C_Login>(new() { Account = _account, IsTestLogin = true });
        Check(missingTest.ErrorCode == AccountError.InvalidCredentials, "Test login also requires explicit registration");
        var invalidTest = await rpc.CallAsync<C2G_Login, G2C_Login>(new() { Account = "bad name", IsTestLogin = true });
        Check(invalidTest.ErrorCode == AccountError.InvalidAccount, "Test login validates the account");
        var invalid = await rpc.CallAsync<C2G_Register, G2C_Register>(new() { Account = "bad name", Password = Password });
        Check(invalid.ErrorCode == AccountError.InvalidAccount, "Registration validates the account");
        var weak = await rpc.CallAsync<C2G_Register, G2C_Register>(new() { Account = _account, Password = "short" });
        Check(weak.ErrorCode == AccountError.InvalidPassword, "Registration validates the password");

        var registered = await rpc.CallAsync<C2G_Register, G2C_Register>(new() { Account = _account, Password = Password });
        Check(registered.ErrorCode == 0 && registered.PlayerId != 0, "Registration persists a player");
        _playerId = registered.PlayerId;
        var duplicate = await rpc.CallAsync<C2G_Register, G2C_Register>(new()
        {
            Account = " " + _account.ToUpperInvariant() + " ", Password = Password
        });
        Check(duplicate.ErrorCode == AccountError.AccountAlreadyExists, "Account uniqueness uses normalized names");

        var wrong = await rpc.CallAsync<C2G_Login, G2C_Login>(new() { Account = _account, Password = "wrong-password" });
        Check(wrong.ErrorCode == AccountError.InvalidCredentials, "Login rejects an incorrect password");
        var login = await rpc.CallAsync<C2G_Login, G2C_Login>(new() { Account = _account.ToUpperInvariant(), Password = Password });
        Check(login.ErrorCode == 0 && login.Player.PlayerId == _playerId && login.Player.Level == 1
            && login.Player.Experience == 0 && !string.IsNullOrEmpty(login.Token), "Login returns the initial player save");

        var rejectedName = await rpc.CallAsync<C2G_UpdateNickname, G2C_UpdateNickname>(new() { Nickname = " " });
        Check(rejectedName.ErrorCode == AccountError.InvalidNickname, "Nickname validation rejects empty names");
        var updated = await rpc.CallAsync<C2G_UpdateNickname, G2C_UpdateNickname>(new() { Nickname = SavedNickname });
        Check(updated.ErrorCode == 0 && updated.Player.Nickname == SavedNickname, "Nickname updates return the saved profile");
        var loaded = await rpc.CallAsync<C2G_GetPlayer, G2C_GetPlayer>(new());
        Check(loaded.ErrorCode == 0 && loaded.Player.Nickname == SavedNickname, "Authenticated reads return the saved profile");

        using var other = new RpcClient(port);
        var denied = await other.CallAsync<C2G_UpdateNickname, G2C_UpdateNickname>(new() { Nickname = "unauthenticated" });
        Check(denied.ErrorCode == AccountError.LoginRequired, "Unauthenticated writes are refused");

        var accounts = _client.GetDatabase(DatabaseName).GetCollection<AccountDocument>("Accounts");
        var stored = await accounts.Find(account => account.Id == _playerId).SingleAsync();
        Check(stored.Nickname == SavedNickname && stored.Level == 1 && stored.Experience == 0,
            "The acknowledged update is already in MongoDB and preserves server-owned fields");
        using var testRpc = new RpcClient(port);
        var passwordless = await testRpc.CallAsync<C2G_Login, G2C_Login>(new()
        {
            Account = " " + _account.ToUpperInvariant() + " ", IsTestLogin = true
        });
        Check(passwordless.ErrorCode == 0 && passwordless.Player.PlayerId == _playerId
            && passwordless.Player.Nickname == SavedNickname && !string.IsNullOrEmpty(passwordless.Token),
            "Debug test login needs only the account and restores the existing player save");
        var testProfile = await testRpc.CallAsync<C2G_GetPlayer, G2C_GetPlayer>(new());
        Check(testProfile.ErrorCode == 0 && testProfile.Player.PlayerId == _playerId,
            "Test login authenticates the session for player reads");
        Console.WriteLine("PASS: account-only Debug login restores the save and authenticates the session");
        Check(stored.PasswordSalt.Length == 16 && stored.PasswordHash.Length == 32 && stored.PasswordIterations >= 600000,
            "Passwords are stored with a salted password derivation function");
        Check(!stored.ToBsonDocument().ToJson().Contains(Password), "No plaintext password is stored");

        string racedAccount = "race_" + Guid.NewGuid().ToString("N")[..16];
        using var first = new RpcClient(port);
        using var second = new RpcClient(port);
        var results = await Task.WhenAll(
            first.CallAsync<C2G_Register, G2C_Register>(new() { Account = racedAccount, Password = Password }),
            second.CallAsync<C2G_Register, G2C_Register>(new() { Account = racedAccount, Password = Password }));
        Check(results.Count(result => result.ErrorCode == 0) == 1
            && results.Count(result => result.ErrorCode == AccountError.AccountAlreadyExists) == 1,
            "Concurrent registration creates exactly one account");
        Check(await accounts.CountDocumentsAsync(account => account.NormalizedAccount == racedAccount.ToUpperInvariant()) == 1,
            "The database contains no duplicate registration");
        Console.WriteLine("PASS: explicit registration, password verification, authorization, atomic saves and unique accounts");
    }

    public async Task CheckPendingWriteShutdownAsync(int port, int processId)
    {
        string account = "shutdown_" + Guid.NewGuid().ToString("N")[..12];
        using var rpc = new RpcClient(port);
        Task<G2C_Register> pending = rpc.CallAsync<C2G_Register, G2C_Register>(new()
        {
            Account = account, Password = Password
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
