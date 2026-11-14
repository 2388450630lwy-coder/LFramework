using System.Security.Cryptography;
using Entity.Accounts;
using Fantasy;
using Fantasy.Async;
using Fantasy.Network;
using Fantasy.Network.Interface;
using Hotfix.Accounts;

namespace Hotfix.Network;

public sealed class C2G_LoginHandler : MessageRPC<C2G_Login, G2C_Login>
{
    protected override async FTask Run(Session session, C2G_Login request, G2C_Login response, Action reply)
    {
        await AccountRpc.RunAsync(session, request, response, reply, RunAsync);
    }

    private async Task RunAsync(Session session, C2G_Login request, G2C_Login response)
    {
#if !DEBUG
        if (request.IsTestLogin)
        {
            response.ErrorCode = AccountError.InvalidCredentials;
            return;
        }
#endif
        string normalized;
        response.ErrorCode = request.IsTestLogin
            ? AccountValidation.ValidateAccount(request.Account, out normalized)
            : AccountValidation.ValidateCredentials(request.Account, request.Password, out normalized);
        if (response.ErrorCode != 0)
        {
            return;
        }

        var identity = session.GetOrAddComponent<AccountSession>();
        if (identity.IsAuthenticating)
        {
            response.ErrorCode = AccountError.RequestBusy;
            return;
        }

        long runtimeId = session.RuntimeId;
        identity.IsAuthenticating = true;
        identity.AccountId = 0;
        identity.Token = string.Empty;
        try
        {
            var account = await AccountRpc.GetRepository(session).FindByAccountAsync(normalized);
            if (account == null || (!request.IsTestLogin
                && !await Task.Run(() => PasswordHasher.Verify(account, request.Password))))
            {
                response.ErrorCode = AccountError.InvalidCredentials;
                return;
            }
            if (session.RuntimeId != runtimeId || session.IsDisposed)
            {
                return;
            }

            identity.AccountId = account.Id;
            identity.Token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
            response.Token = identity.Token;
            response.Player = AccountRpc.ToProfile(account);
        }
        finally
        {
            if (session.RuntimeId == runtimeId && !session.IsDisposed)
            {
                identity.IsAuthenticating = false;
            }
        }
    }
}
