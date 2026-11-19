using Entity.Accounts;
using Fantasy;
using Fantasy.Async;
using Fantasy.Network;
using Fantasy.Network.Interface;
using ItemType = cfg.ItemType;
using ErrorCodes = cfg.ErrorCodes;

namespace Hotfix.Network;

public sealed class C2G_SetAppearanceHandler : MessageRPC<C2G_SetAppearance, G2C_SetAppearance>
{
    protected override async FTask Run(Session session, C2G_SetAppearance request, G2C_SetAppearance response, Action reply)
    {
        await AccountRpc.RunAsync(session, request, response, reply, RunAsync);
    }

    private async Task RunAsync(Session session, C2G_SetAppearance request, G2C_SetAppearance response)
    {
        long accountId = session.GetComponent<AccountSession>()?.AccountId ?? 0;
        if (accountId == 0)
        {
            response.ErrorCode = ErrorCodes.ErrorLoginRequired;
            return;
        }

        Scene scene = session.Scene;
        var account = await AccountRpc.GetRepository(session).SetAppearanceAsync(accountId,
            (ItemType)request.ItemType, request.AppearanceId);
        if (account == null)
        {
            response.ErrorCode = ErrorCodes.ErrorAppearanceUnavailable;
            return;
        }

        response.Player = AccountRpc.ToProfile(account);
        AccountRpc.PushPlayerChanged(scene, account, session);
    }
}
