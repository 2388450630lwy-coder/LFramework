namespace Entity.Accounts;

public sealed class PlayerAppearanceDocument
{
    public int ItemId { get; set; }
    public long ExpiresAtUtc { get; set; }

    public bool IsExpired(long nowUtc)
    {
        return ExpiresAtUtc > 0 && ExpiresAtUtc <= nowUtc;
    }
}
