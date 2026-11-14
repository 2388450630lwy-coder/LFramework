using Entity.Accounts;

namespace Hotfix.Accounts;

public static class AccountValidation
{
    public static uint ValidateCredentials(string? account, string? password, out string normalizedAccount)
    {
        uint errorCode = ValidateAccount(account, out normalizedAccount);
        if (errorCode != 0)
        {
            return errorCode;
        }
        if (password == null || password.Length is < 8 or > 128)
        {
            return AccountError.InvalidPassword;
        }
        return 0;
    }

    public static uint ValidateAccount(string? account, out string normalizedAccount)
    {
        normalizedAccount = string.Empty;
        string trimmed = account?.Trim() ?? string.Empty;
        if (trimmed.Length is < 3 or > 32 || trimmed.Any(character => !char.IsAsciiLetterOrDigit(character)
            && character != '_'))
        {
            return AccountError.InvalidAccount;
        }
        normalizedAccount = trimmed.ToUpperInvariant();
        return 0;
    }
}
