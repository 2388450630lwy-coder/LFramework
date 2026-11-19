using System.Buffers.Binary;
using System.IO.Pipes;
using System.Net;
using System.Net.Sockets;
using Entity.Accounts;
using Fantasy;
using Fantasy.Network.Interface;
using Fantasy.PacketParser;
using Hotfix.Accounts;
using Hotfix.Items;
using LightProto;
using MongoDB.Bson;
using MongoDB.Driver;
using ItemType = cfg.ItemType;
using ErrorCodes = cfg.ErrorCodes;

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
        Check(unauthorized.ErrorCode == ErrorCodes.ErrorLoginRequired, "A new connection must authenticate");
        var unauthorizedSet = await rpc.CallAsync<C2G_SetAppearance, G2C_SetAppearance>(new()
        {
            ItemType = (int)ItemType.Avatar, AppearanceId = 1001
        });
        Check(unauthorizedSet.ErrorCode == ErrorCodes.ErrorLoginRequired, "Appearance changes require authentication");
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
                Check(rejected.ErrorCode == ErrorCodes.ErrorInvalidCredentials,
                    "Release refuses unverified account login regardless of the test flag");
            }
            string missingAccount = _account + "_release";
            var rejectedLogin = await rpc.CallAsync<C2G_Login, G2C_Login>(new()
            {
                Account = missingAccount, IsTestLogin = true
            });
            var rejectedCreate = await rpc.CallAsync<C2G_Register, G2C_Register>(new() { Account = missingAccount });
            Check(rejectedLogin.ErrorCode == ErrorCodes.ErrorInvalidCredentials
                && rejectedCreate.ErrorCode == ErrorCodes.ErrorInvalidCredentials
                && await accounts.CountDocumentsAsync(account => account.NormalizedAccount
                    == missingAccount.ToUpperInvariant()) == 0,
                "Release account-only requests cannot create accounts");
            var stored = await accounts.Find(account => account.Id == _playerId).SingleAsync();
            Check(stored.Nickname == SavedNickname && stored.Level == 1 && stored.Experience == 0
                && stored.AvatarId == 1002 && stored.AvatarFrameId == 1003,
                "The same player save survives server restart");
            Console.WriteLine("PASS: restart preserves player data and refuses Release direct login");
            return;
        }

        var unverified = await rpc.CallAsync<C2G_Login, G2C_Login>(new() { Account = _account });
        Check(unverified.ErrorCode == ErrorCodes.ErrorInvalidCredentials
            && await accounts.CountDocumentsAsync(account => account.NormalizedAccount == _account.ToUpperInvariant()) == 0,
            "An unverified non-editor login cannot create an account before SDK integration");
        var invalidLogin = await rpc.CallAsync<C2G_Login, G2C_Login>(new() { Account = "bad name", IsTestLogin = true });
        Check(invalidLogin.ErrorCode == ErrorCodes.ErrorInvalidAccount, "Direct login validates the account");
        var invalidCreate = await rpc.CallAsync<C2G_Register, G2C_Register>(new() { Account = "bad name" });
        Check(invalidCreate.ErrorCode == ErrorCodes.ErrorInvalidAccount, "Account creation validates the account");
        await CheckTestAccountCreationAsync(port);
        var login = await rpc.CallAsync<C2G_Login, G2C_Login>(new() { Account = _account, IsTestLogin = true });
        Check(login.ErrorCode == 0 && login.Player.PlayerId == _playerId && login.Player.Level == 1
            && login.Player.Experience == 0 && !string.IsNullOrEmpty(login.Token),
            "Account-only login returns the persisted initial player");

        var rejectedName = await rpc.CallAsync<C2G_UpdateNickname, G2C_UpdateNickname>(new() { Nickname = " " });
        Check(rejectedName.ErrorCode == ErrorCodes.ErrorInvalidNickname, "Nickname validation rejects empty names");
        var updated = await rpc.CallAsync<C2G_UpdateNickname, G2C_UpdateNickname>(new() { Nickname = SavedNickname });
        Check(updated.ErrorCode == 0 && updated.Player.Nickname == SavedNickname, "Nickname updates return the saved profile");
        var loaded = await rpc.CallAsync<C2G_GetPlayer, G2C_GetPlayer>(new());
        Check(loaded.ErrorCode == 0 && loaded.Player.Nickname == SavedNickname, "Authenticated reads return the saved profile");
        await CheckAppearanceAsync(rpc, accounts, documents);

        using var other = new RpcClient(port);
        var denied = await other.CallAsync<C2G_UpdateNickname, G2C_UpdateNickname>(new() { Nickname = "unauthenticated" });
        Check(denied.ErrorCode == ErrorCodes.ErrorLoginRequired, "Unauthenticated writes are refused");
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

        Console.WriteLine("PASS: account-only login, idempotent creation, authorization, atomic saves and unique accounts");
    }

    private async Task CheckAppearanceAsync(RpcClient rpc, IMongoCollection<AccountDocument> accounts,
        IMongoCollection<BsonDocument> documents)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("_id", _playerId);
        var fixture = Builders<AccountDocument>.Update
            .Push(account => account.Items, new PlayerItemDocument { ItemId = 2003, Count = 1 })
            .PushEach(account => account.Appearances,
                [new PlayerAppearanceDocument { ItemId = 2004, ExpiresAtUtc = 1 },
                    new PlayerAppearanceDocument { ItemId = 2008 }]);
        await accounts.UpdateOneAsync(account => account.Id == _playerId, fixture);
        var repository = new AccountRepository(_client.GetDatabase(DatabaseName));

        var invalid = await rpc.CallAsync<C2G_SetAppearance, G2C_SetAppearance>(new()
        {
            ItemType = (int)ItemType.Currency, AppearanceId = 1001
        });
        Check(invalid.ErrorCode == ErrorCodes.ErrorAppearanceUnavailable, "Appearance RPC rejects other item types");

        foreach (int appearanceId in new[] { 1002, 1003, 1004 })
        {
            var denied = await rpc.CallAsync<C2G_SetAppearance, G2C_SetAppearance>(new()
            {
                ItemType = (int)ItemType.Avatar, AppearanceId = appearanceId
            });
            Check(denied.ErrorCode == ErrorCodes.ErrorAppearanceUnavailable,
                "Appearance RPC rejects pending, expired, and unowned appearances");
        }

        var profile = await rpc.CallAsync<C2G_GetPlayer, G2C_GetPlayer>(new());
        Check(profile.Player.AvatarId == 1001 && profile.Player.AvatarFrameId == 1001
            && profile.Player.Items.Single(item => item.ItemId == 2003) is
                { IsAppearanceUnlockPending: true, AppearanceTicketCount: 1 },
            "Rejected writes preserve equipment and snapshots expose pending unlocks");

        var (useResult, unlocked) = await repository.UseItemAsync(_playerId, 2003, 1);
        Check(useResult == ItemUseResult.Success && unlocked is { AvatarId: 1001, InventoryVersion: 1 }
            && !unlocked.Items.Exists(item => item.ItemId == 2003)
            && unlocked.Appearances.Exists(appearance => appearance.ItemId == 2003 && appearance.ExpiresAtUtc == 0),
            "Using a ticket moves it from the bag to appearance ownership without equipping it");
        var avatar = await rpc.CallAsync<C2G_SetAppearance, G2C_SetAppearance>(new()
        {
            ItemType = (int)ItemType.Avatar, AppearanceId = 1002
        });
        Check(avatar.ErrorCode == 0 && avatar.Player.AvatarId == 1002 && avatar.Player.AvatarFrameId == 1001,
            "Appearance RPC equips only the requested unlocked avatar");
        var frame = await rpc.CallAsync<C2G_SetAppearance, G2C_SetAppearance>(new()
        {
            ItemType = (int)ItemType.AvatarFrame, AppearanceId = 1003
        });
        Check(frame.ErrorCode == 0 && frame.Player.AvatarId == 1002 && frame.Player.AvatarFrameId == 1003,
            "Appearance RPC equips an unlocked avatar frame and preserves the avatar slot");
        var persisted = await documents.Find(filter).SingleAsync();
        Check(persisted["AvatarId"].AsInt32 == 1002 && persisted["AvatarFrameId"].AsInt32 == 1003,
            "Appearance RPC acknowledges only persisted changes");
        Console.WriteLine("PASS: authenticated appearance RPC validates ownership and persists each slot");

        await CheckRewardStackingAsync(repository, documents, filter);
    }

    private async Task CheckRewardStackingAsync(AccountRepository repository, IMongoCollection<BsonDocument> documents,
        FilterDefinition<BsonDocument> player)
    {
        var first = await repository.GrantRewardAsync(_playerId, 1004);
        Check(first != null && first.Items.Single(item => item.ItemId == 4001).Count == 5,
            "Mixed reward persists new materials");

        var grants = await Task.WhenAll(repository.GrantRewardAsync(_playerId, 1004),
            repository.GrantRewardAsync(_playerId, 1004));
        int granted = grants.Count(account => account != null);
        Check(granted > 0, "At least one concurrent grant succeeds");
        var stored = await repository.FindByIdAsync(_playerId);
        Check(stored.Items.Single(item => item.ItemId == 4001).Count == 5 * (1 + granted)
            && stored.Items.Single(item => item.ItemId == 1001).Count == 100 + 50 * (1 + granted),
            "Concurrent successful grants merge balances without losing items or adding duplicate rows");

        await documents.UpdateOneAsync(player & Builders<BsonDocument>.Filter.Eq("Items.ItemId", 1001),
            Builders<BsonDocument>.Update.Set("Items.$.Count", (long)int.MaxValue));
        Check(await repository.GrantRewardAsync(_playerId, 1004) == null, "Reward rejects a full stack");
        var rejected = await repository.FindByIdAsync(_playerId);
        Check(rejected.InventoryVersion == stored.InventoryVersion
            && rejected.Items.Single(item => item.ItemId == 4001).Count == 5 * (1 + granted),
            "A rejected reward leaves all other items untouched");
        Console.WriteLine("PASS: reward storage merges quantities and rejects overflow atomically");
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
