namespace Entity.Accounts;

public static class AccountError
{
    public const uint InvalidAccount = 1001;
    public const uint InvalidPassword = 1002;
    public const uint AccountAlreadyExists = 1003;
    public const uint InvalidCredentials = 1004;
    public const uint LoginRequired = 1005;
    public const uint InvalidNickname = 1006;
    public const uint DatabaseUnavailable = 1007;
    public const uint ServerStopping = 1008;
    public const uint RequestBusy = 1009;
    public const uint InternalError = 1010;
}
