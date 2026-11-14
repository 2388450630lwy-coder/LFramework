using Entity.Accounts;
using Fantasy;
using Fantasy.Async;
using Fantasy.Network;
using Fantasy.Network.Interface;

namespace Hotfix.Network;

public sealed class C2G_UpdateNicknameHandler : MessageRPC<C2G_UpdateNickname, G2C_UpdateNickname>
{
    protected override async FTask Run(Session session, C2G_UpdateNickname request, G2C_UpdateNickname response, Action reply)
    {
        await AccountRpc.RunAsync(session, request, response, reply, RunAsync);
    }

    private async Task RunAsync(Session session, C2G_UpdateNickname request, G2C_UpdateNickname response)
    {
        long accountId = session.GetComponent<AccountSession>()?.AccountId ?? 0;
        if (accountId == 0)
        {
            response.ErrorCode = AccountError.LoginRequired;
            return;
        }
        string nickname = request.Nickname?.Trim() ?? string.Empty;
        if (nickname.Length is < 1 or > 24 || nickname.Any(char.IsControl))
        {
            response.ErrorCode = AccountError.InvalidNickname;
            return;
        }
        var account = await AccountRpc.GetRepository(session).UpdateNicknameAsync(accountId, nickname);
        if (account == null)
        {
            response.ErrorCode = AccountError.LoginRequired;
            return;
        }
        response.Player = AccountRpc.ToProfile(account);
    }
}
