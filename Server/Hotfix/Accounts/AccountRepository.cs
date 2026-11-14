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

    public Task InitializeAsync()
    {
        var index = new CreateIndexModel<AccountDocument>(
            Builders<AccountDocument>.IndexKeys.Ascending(account => account.NormalizedAccount),
            new CreateIndexOptions { Unique = true, Name = "NormalizedAccount_Unique" });
        return _accounts.Indexes.CreateOneAsync(index);
    }

    public Task InsertAsync(AccountDocument account)
    {
        return _accounts.InsertOneAsync(account);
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
