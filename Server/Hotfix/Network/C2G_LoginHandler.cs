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

#if !DEBUG
    private Task RunAsync(Session session, C2G_Login request, G2C_Login response)
    {
        response.ErrorCode = AccountError.InvalidCredentials;
        return Task.CompletedTask;
    }
#else
    private async Task RunAsync(Session session, C2G_Login request, G2C_Login response)
    {
        // SDK 验票尚未接入，只允许编辑器使用的测试登录。
        if (!request.IsTestLogin)
        {
            response.ErrorCode = AccountError.InvalidCredentials;
            return;
        }
        response.ErrorCode = AccountValidation.ValidateAccount(request.Account, out string normalized);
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
            var repository = AccountRpc.GetRepository(session);
            var account = await repository.GetOrCreateAsync(session.Scene.EntityIdFactory.Create,
                request.Account.Trim(), normalized);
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
#endif
}
