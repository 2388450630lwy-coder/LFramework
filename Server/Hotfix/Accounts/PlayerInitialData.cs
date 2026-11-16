using System.Globalization;
using System.Text.Json;
using cfg;
using Entity.Accounts;

namespace Hotfix.Accounts;

public static class PlayerInitialData
{
    private static Reward _reward = null!;
    private static int _avatarId;
    private static int _avatarFrameId;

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
        if (reward.Items.Count == 0)
            throw new InvalidOperationException($"Reward Id={rewardId}: initial items cannot be empty.");

        var itemIds = new HashSet<int>();
        foreach (var entry in reward.Items)
        {
            var item = entry.ItemId_Ref;
            if (item == null || !itemIds.Add(entry.ItemId) || entry.Count <= 0 || entry.Count > item.MaxStack)
                throw new InvalidOperationException($"Reward Id={rewardId}: invalid initial ItemId={entry.ItemId}.");
        }
        CheckEquippedItem(tables, reward, ItemType.Avatar, avatarId);
        CheckEquippedItem(tables, reward, ItemType.AvatarFrame, avatarFrameId);
        _reward = reward;
        _avatarId = avatarId;
        _avatarFrameId = avatarFrameId;
    }

    public static void Apply(AccountDocument account)
    {
        account.AvatarId = _avatarId;
        account.AvatarFrameId = _avatarFrameId;
        account.Items = _reward.Items.Select(item => new PlayerItemDocument
        {
            ItemId = item.ItemId,
            Count = item.Count
        }).ToList();
    }

    private static int ReadInt(TbGlobalData table, string key)
    {
        var entry = table.GetOrDefault(key);
        if (entry == null || entry.Type != "int"
            || !int.TryParse(entry.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
            throw new InvalidOperationException($"GlobalData Key={key}: expected an int value.");
        return value;
    }

    private static void CheckEquippedItem(Tables tables, Reward reward, ItemType type, int id)
    {
        bool hasDefinition = type == ItemType.Avatar
            ? tables.TbAvatar.GetOrDefault(id) != null
            : tables.TbAvatarFrame.GetOrDefault(id) != null;
        bool hasEquippedItem = hasDefinition && reward.Items.Any(entry => entry.ItemId_Ref.ItemType == type
            && entry.ItemId_Ref.RelationId == id);
        if (!hasEquippedItem)
            throw new InvalidOperationException($"Reward Id={reward.Id}: default {type} Id={id} is not owned or invalid.");
    }
}
