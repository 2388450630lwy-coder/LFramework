using Entity.Accounts;
using Fantasy;
using Fantasy.Async;
using Fantasy.Network;
using Fantasy.Network.Interface;

namespace Hotfix.Network;

public sealed class C2G_GetPlayerHandler : MessageRPC<C2G_GetPlayer, G2C_GetPlayer>
{
    protected override async FTask Run(Session session, C2G_GetPlayer request, G2C_GetPlayer response, Action reply)
    {
        await AccountRpc.RunAsync(session, request, response, reply, RunAsync);
    }

    private async Task RunAsync(Session session, C2G_GetPlayer request, G2C_GetPlayer response)
    {
        long accountId = session.GetComponent<AccountSession>()?.AccountId ?? 0;
        if (accountId == 0)
        {
            response.ErrorCode = AccountError.LoginRequired;
            return;
        }
        var account = await AccountRpc.GetRepository(session).FindByIdAsync(accountId);
        if (account == null)
        {
            response.ErrorCode = AccountError.LoginRequired;
            return;
        }
        response.Player = AccountRpc.ToProfile(account);
    }
}
