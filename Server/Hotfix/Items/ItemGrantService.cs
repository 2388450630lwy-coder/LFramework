using cfg;
using Entity.Accounts;

namespace Hotfix.Items;

internal static class ItemGrantService
{
    public static bool TryGrantReward(AccountDocument account, Reward reward)
    {
        if (reward.Items.Count == 0)
            throw new InvalidOperationException($"Reward Id={reward.Id}: items cannot be empty.");

        var items = new List<PlayerItemDocument>(account.Items);
        foreach (var entry in reward.Items)
        {
            var definition = entry.ItemId_Ref;
            if (definition == null || entry.Count <= 0)
                throw new InvalidOperationException($"Reward Id={reward.Id}: invalid ItemId={entry.ItemId}.");

            if (definition.AcquireAction == AcquireAction.Vanish)
                continue;
            if (definition.AcquireAction != AcquireAction.StoreToBag
                && (definition.ItemType, definition.AcquireAction) != (ItemType.Currency, AcquireAction.InstantConsume))
                throw new InvalidOperationException($"Reward Id={reward.Id}: unsupported acquire action for ItemId={entry.ItemId}.");

            int index = items.FindIndex(item => item.ItemId == entry.ItemId);
            long available = index < 0 ? 0 : items[index].Count;
            if (entry.Count > definition.MaxStack - available)
                return false;

            var updated = new PlayerItemDocument
            {
                ItemId = entry.ItemId,
                Count = available + entry.Count
            };

            if (index < 0)
                items.Add(updated);
            else
                items[index] = updated;
        }

        account.Items = items;
        return true;
    }
}
