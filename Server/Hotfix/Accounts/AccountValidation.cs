using ErrorCodes = cfg.ErrorCodes;

namespace Hotfix.Accounts;

public static class AccountValidation
{
    public static uint ValidateAccount(string? account, out string normalizedAccount)
    {
        normalizedAccount = string.Empty;
        string trimmed = account?.Trim() ?? string.Empty;
        if (trimmed.Length is < 3 or > 32 || trimmed.Any(character => !char.IsAsciiLetterOrDigit(character)
            && character != '_'))
        {
            return ErrorCodes.ErrorInvalidAccount;
        }
        normalizedAccount = trimmed.ToUpperInvariant();
        return 0;
    }
}
