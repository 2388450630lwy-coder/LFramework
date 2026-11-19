using cfg;
using Entity.Accounts;

namespace Hotfix.Items;

internal interface IItemUse
{
    ItemUseResult CanUse(AccountDocument account, Item definition, long count);

    void Use(AccountDocument account, Item definition, long count, long nowUtc);
}
