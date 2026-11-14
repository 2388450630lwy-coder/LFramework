namespace Entity.Accounts;

public sealed class AccountSession : Fantasy.Entitas.Entity
{
    public long AccountId { get; set; }
    public string Token { get; set; } = string.Empty;
    public bool IsAuthenticating { get; set; }

    public override void Dispose()
    {
        AccountId = 0;
        Token = string.Empty;
        IsAuthenticating = false;
        base.Dispose();
    }
}
