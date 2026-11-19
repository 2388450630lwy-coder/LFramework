using cfg;
using Entity.Accounts;

namespace Hotfix.Items;

public sealed class ItemUseService(TbItem items)
{
    private static readonly AppearanceItemUse Appearance = new();
    private static readonly Dictionary<ItemType, IItemUse> Handlers = new()
    {
        [ItemType.Avatar] = Appearance,
        [ItemType.AvatarFrame] = Appearance
    };

    public ItemUseResult TryUse(AccountDocument account, int itemId, long count, long nowUtc)
    {
        if (count <= 0)
            return ItemUseResult.InvalidCount;

        var definition = items.GetOrDefault(itemId);
        if (definition == null)
            return ItemUseResult.UnknownItem;

        if (definition.AcquireAction != AcquireAction.StoreToBag
            || definition.ItemPermission is not (ItemPermission.UsableSell or ItemPermission.UsableNonSell))
            return ItemUseResult.NotUsable;

        if (Handlers.TryGetValue(definition.ItemType, out var handler))
        {
            var result = handler.CanUse(account, definition, count);
            if (result != ItemUseResult.Success)
                return result;
        }

        var ownedItem = account.Items.Find(item => item.ItemId == itemId);
        if (ownedItem == null || ownedItem.Count < count)
            return ItemUseResult.InsufficientItems;
        if (handler == null)
            return ItemUseResult.NoHandler;

        handler.Use(account, definition, count, nowUtc);
        ownedItem.Count -= count;
        if (ownedItem.Count == 0)
            account.Items.Remove(ownedItem);
        return ItemUseResult.Success;
    }
}
