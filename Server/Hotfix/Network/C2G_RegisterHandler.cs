using Fantasy;
using Fantasy.Async;
using Fantasy.Network;
using Fantasy.Network.Interface;
using Hotfix.Accounts;
using ErrorCodes = cfg.ErrorCodes;

namespace Hotfix.Network;

public sealed class C2G_RegisterHandler : MessageRPC<C2G_Register, G2C_Register>
{
    protected override async FTask Run(Session session, C2G_Register request, G2C_Register response, Action reply)
    {
        await AccountRpc.RunAsync(session, request, response, reply, RunAsync);
    }

#if !DEBUG
    private Task RunAsync(Session session, C2G_Register request, G2C_Register response)
    {
        response.ErrorCode = ErrorCodes.ErrorInvalidCredentials;
        return Task.CompletedTask;
    }
#else
    private async Task RunAsync(Session session, C2G_Register request, G2C_Register response)
    {
        response.ErrorCode = AccountValidation.ValidateAccount(request.Account, out string normalized);
        if (response.ErrorCode != 0)
        {
            return;
        }

        var repository = AccountRpc.GetRepository(session);
        var account = await repository.GetOrCreateAsync(session.Scene.EntityIdFactory.Create,
            request.Account.Trim(), normalized);
        response.PlayerId = account.Id;
    }
#endif
}
