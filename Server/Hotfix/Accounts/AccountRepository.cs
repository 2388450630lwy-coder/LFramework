using Entity.Accounts;
using Hotfix.Items;
using MongoDB.Driver;
using ItemType = cfg.ItemType;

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

    public async Task<AccountDocument?> GrantRewardAsync(long accountId, int rewardId)
    {
        var reward = PlayerInitialData.Rewards[rewardId];
        var account = await FindByIdAsync(accountId);
        if (account == null || !ItemGrantService.TryGrantReward(account, reward))
            return null;

        return await SaveItemsAsync(account, DateTime.UtcNow);
    }

    public async Task<(ItemUseResult Result, AccountDocument? Account)> UseItemAsync(long accountId, int itemId, long count)
    {
        var account = await FindByIdAsync(accountId);
        if (account == null)
            return (ItemUseResult.AccountNotFound, null);

        var now = DateTimeOffset.UtcNow;
        var result = PlayerInitialData.ItemUse.TryUse(account, itemId, count, now.ToUnixTimeSeconds());
        if (result != ItemUseResult.Success)
            return (result, null);

        var saved = await SaveItemsAsync(account, now.UtcDateTime);
        return saved == null ? (ItemUseResult.RequestBusy, null) : (ItemUseResult.Success, saved);
    }

    private async Task<AccountDocument?> SaveItemsAsync(AccountDocument account, DateTime nowUtc)
    {
        var filters = Builders<AccountDocument>.Filter;
        var version = filters.Eq(player => player.InventoryVersion, account.InventoryVersion);
        var updates = Builders<AccountDocument>.Update.Set(player => player.Items, account.Items)
            .Set(player => player.Appearances, account.Appearances)
            .Set(player => player.UpdatedAtUtc, nowUtc)
            .Inc(player => player.InventoryVersion, 1);
        return await _accounts.FindOneAndUpdateAsync(filters.Eq(player => player.Id, account.Id) & version,
            updates, new FindOneAndUpdateOptions<AccountDocument> { ReturnDocument = ReturnDocument.After });
    }

    internal async Task<AccountDocument?> SetAppearanceAsync(long accountId, ItemType type, int appearanceId)
    {
        if (type is not (ItemType.Avatar or ItemType.AvatarFrame) || appearanceId <= 0)
            return null;

        var itemIds = PlayerInitialData.GetAppearanceItemIds(type, appearanceId);
        if (itemIds.Length == 0)
            return null;

        var now = DateTime.UtcNow;
        long nowUtc = new DateTimeOffset(now).ToUnixTimeSeconds();
        var appearance = Builders<PlayerAppearanceDocument>.Filter;
        var unlocked = appearance.In(owned => owned.ItemId, itemIds)
            & (appearance.Eq(owned => owned.ExpiresAtUtc, 0) | appearance.Gt(owned => owned.ExpiresAtUtc, nowUtc));
        var filter = Builders<AccountDocument>.Filter.Eq(account => account.Id, accountId)
            & Builders<AccountDocument>.Filter.ElemMatch(account => account.Appearances, unlocked);
        var updates = Builders<AccountDocument>.Update;
        var update = type == ItemType.Avatar
            ? updates.Set(account => account.AvatarId, appearanceId)
            : updates.Set(account => account.AvatarFrameId, appearanceId);
        return await _accounts.FindOneAndUpdateAsync(filter, update.Set(account => account.UpdatedAtUtc, now),
            new FindOneAndUpdateOptions<AccountDocument> { ReturnDocument = ReturnDocument.After });
    }
}
