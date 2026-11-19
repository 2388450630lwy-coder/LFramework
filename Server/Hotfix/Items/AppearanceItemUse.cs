using cfg;
using Entity.Accounts;

namespace Hotfix.Items;

internal sealed class AppearanceItemUse : IItemUse
{
    public ItemUseResult CanUse(AccountDocument account, Item definition, long count)
    {
        if (account.Appearances.Exists(appearance => appearance.ItemId == definition.Id && appearance.ExpiresAtUtc == 0))
            return ItemUseResult.AlreadyUnlocked;

        if (count > 1 && definition.DurationSeconds == 0)
            return ItemUseResult.InvalidCount;

        return ItemUseResult.Success;
    }

    public void Use(AccountDocument account, Item definition, long count, long nowUtc)
    {
        var appearance = account.Appearances.Find(appearance => appearance.ItemId == definition.Id);
        long expiresAtUtc = definition.DurationSeconds == 0 ? 0
            : checked(Math.Max(nowUtc, appearance?.ExpiresAtUtc ?? 0) + count * definition.DurationSeconds);

        if (appearance == null)
        {
            appearance = new PlayerAppearanceDocument { ItemId = definition.Id };
            account.Appearances.Add(appearance);
        }
        appearance.ExpiresAtUtc = expiresAtUtc;
    }
}
