namespace Hotfix.Items;

public enum ItemUseResult
{
    Success,
    InvalidCount,
    UnknownItem,
    NotUsable,
    InsufficientItems,
    NoHandler,
    AlreadyUnlocked,
    AccountNotFound,
    RequestBusy
}
