using Entity.Accounts;
using MongoDB.Driver;

namespace Hotfix.Accounts;

public sealed class AccountRepository
{
    public const string CollectionName = "Accounts";
    private readonly IMongoCollection<AccountDocument> _accounts;

    public AccountRepository(IMongoDatabase database)
    {
        _accounts = database.GetCollection<AccountDocument>(CollectionName);
    }

    public async Task InitializeAsync()
    {
        var index = new CreateIndexModel<AccountDocument>(
            Builders<AccountDocument>.IndexKeys.Ascending(account => account.NormalizedAccount),
            new CreateIndexOptions { Unique = true, Name = "NormalizedAccount_Unique" });
        await _accounts.Indexes.CreateOneAsync(index);

        // 旧账号保留身份与存档，只移除已废弃的密码字段。
        var legacyPasswords = Builders<AccountDocument>.Filter.Exists("PasswordSalt")
            | Builders<AccountDocument>.Filter.Exists("PasswordHash")
            | Builders<AccountDocument>.Filter.Exists("PasswordIterations");
        var removePasswords = Builders<AccountDocument>.Update.Unset("PasswordSalt")
            .Unset("PasswordHash").Unset("PasswordIterations");
        await _accounts.UpdateManyAsync(legacyPasswords, removePasswords);
    }

    public async Task<AccountDocument> GetOrCreateAsync(long accountId, string accountName, string normalized)
    {
        var account = await FindByAccountAsync(normalized);
        if (account != null)
        {
            return account;
        }

        account = new AccountDocument
        {
            Id = accountId,
            Account = accountName,
            NormalizedAccount = normalized,
            Nickname = accountName,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        PlayerInitialData.Apply(account);
        try
        {
            await _accounts.InsertOneAsync(account);
            return account;
        }
        catch (MongoWriteException error) when (error.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return await FindByAccountAsync(normalized);
        }
    }

    public Task<AccountDocument> FindByAccountAsync(string normalizedAccount)
    {
        return _accounts.Find(account => account.NormalizedAccount == normalizedAccount).FirstOrDefaultAsync();
    }

    public Task<AccountDocument> FindByIdAsync(long accountId)
    {
        return _accounts.Find(account => account.Id == accountId).FirstOrDefaultAsync();
    }

    public Task<AccountDocument> UpdateNicknameAsync(long accountId, string nickname)
    {
        var update = Builders<AccountDocument>.Update.Set(account => account.Nickname, nickname)
            .Set(account => account.UpdatedAtUtc, DateTime.UtcNow);
        return _accounts.FindOneAndUpdateAsync(account => account.Id == accountId, update,
            new FindOneAndUpdateOptions<AccountDocument> { ReturnDocument = ReturnDocument.After });
    }
}
