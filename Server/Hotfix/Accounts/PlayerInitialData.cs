using System.Globalization;
using System.Text.Json;
using cfg;
using Entity.Accounts;
using Hotfix.Items;

namespace Hotfix.Accounts;

public static class PlayerInitialData
{
    private static TbItem _items = null!;
    private static Reward _reward = null!;
    private static int _avatarId;
    private static int _avatarFrameId;
    private static int _avatarItemId;
    private static int _avatarFrameItemId;
    internal static TbReward Rewards { get; private set; } = null!;
    internal static ItemUseService ItemUse { get; private set; } = null!;

    public static void Initialize(string directory)
    {
        var tables = new Tables(name =>
        {
            using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, name + ".json")));
            return document.RootElement.Clone();
        });
        int rewardId = ReadInt(tables.TbGlobalData, "DefaultPlayerRewardId");
        int avatarId = ReadInt(tables.TbGlobalData, "DefaultPlayerAvatarId");
        int avatarFrameId = ReadInt(tables.TbGlobalData, "DefaultPlayerAvatarFrameId");
        var reward = tables.TbReward.GetOrDefault(rewardId)
            ?? throw new InvalidOperationException($"DefaultPlayerRewardId={rewardId}: Reward not found.");
        if (!ItemGrantService.TryGrantReward(new AccountDocument(), reward))
            throw new InvalidOperationException($"Reward Id={rewardId}: initial item quantity exceeds MaxStack.");

        _avatarItemId = GetDefaultAppearanceItemId(tables, reward, ItemType.Avatar, avatarId);
        _avatarFrameItemId = GetDefaultAppearanceItemId(tables, reward, ItemType.AvatarFrame, avatarFrameId);
        _items = tables.TbItem;
        _reward = reward;
        _avatarId = avatarId;
        _avatarFrameId = avatarFrameId;
        Rewards = tables.TbReward;
        ItemUse = new ItemUseService(_items);
    }

    public static void Apply(AccountDocument account)
    {
        long nowUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (!ItemGrantService.TryGrantReward(account, _reward)
            || ItemUse.TryUse(account, _avatarItemId, 1, nowUtc) != ItemUseResult.Success
            || ItemUse.TryUse(account, _avatarFrameItemId, 1, nowUtc) != ItemUseResult.Success)
            throw new InvalidOperationException($"Reward Id={_reward.Id}: failed to initialize player items.");
        account.AvatarId = _avatarId;
        account.AvatarFrameId = _avatarFrameId;
    }

    internal static (int AvatarId, int AvatarFrameId) GetActiveAppearance(AccountDocument account, long nowUtc)
    {
        return (GetActiveAppearanceId(account, ItemType.Avatar, account.AvatarId, _avatarId, nowUtc),
            GetActiveAppearanceId(account, ItemType.AvatarFrame, account.AvatarFrameId, _avatarFrameId, nowUtc));
    }

    internal static int[] GetAppearanceItemIds(ItemType type, int appearanceId)
    {
        return _items.DataList.Where(item => item.ItemType == type && item.RelationId == appearanceId)
            .Select(item => item.Id).ToArray();
    }

    internal static Item? GetItemDefinition(int itemId)
    {
        return _items.GetOrDefault(itemId);
    }

    private static int GetActiveAppearanceId(AccountDocument account, ItemType type, int equippedId, int defaultId,
        long nowUtc)
    {
        if (equippedId == 0 || OwnsAppearance(equippedId))
            return equippedId;

        return OwnsAppearance(defaultId) ? defaultId : 0;

        bool OwnsAppearance(int appearanceId)
        {
            return account.Appearances.Exists(item => !item.IsExpired(nowUtc)
                && _items.GetOrDefault(item.ItemId) is { } definition
                && definition.ItemType == type && definition.RelationId == appearanceId);
        }
    }

    private static int ReadInt(TbGlobalData table, string key)
    {
        var entry = table.GetOrDefault(key);
        if (entry == null || entry.Type != "int"
            || !int.TryParse(entry.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
            throw new InvalidOperationException($"GlobalData Key={key}: expected an int value.");
        return value;
    }

    private static int GetDefaultAppearanceItemId(Tables tables, Reward reward, ItemType type, int id)
    {
        bool hasDefinition = type == ItemType.Avatar
            ? tables.TbAvatar.GetOrDefault(id) != null
            : tables.TbAvatarFrame.GetOrDefault(id) != null;
        var item = reward.Items.Select(entry => entry.ItemId_Ref).FirstOrDefault(item => item.ItemType == type
            && item.RelationId == id && item.DurationSeconds == 0 && item.AcquireAction == AcquireAction.StoreToBag
            && item.ItemPermission is ItemPermission.UsableSell or ItemPermission.UsableNonSell);
        if (!hasDefinition || item == null)
            throw new InvalidOperationException($"Reward Id={reward.Id}: default {type} Id={id} is not owned or invalid.");

        return item.Id;
    }
}
