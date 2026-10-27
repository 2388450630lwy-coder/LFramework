using System;
using Fantasy;
using Fantasy.Async;
using Fantasy.Network;
using Fantasy.Network.Interface;

namespace Hotfix.Network;

public sealed class C2G_LoginHandler : MessageRPC<C2G_Login, G2C_Login>
{
    private const uint ErrorInvalidAccount = 1001;
    private const uint ErrorInvalidPassword = 1002;

    protected override async FTask Run(Session session, C2G_Login request, G2C_Login response, Action reply)
    {
        if (string.IsNullOrWhiteSpace(request.Account))
        {
            response.ErrorCode = ErrorInvalidAccount;
            await FTask.CompletedTask;
            return;
        }

        if (string.IsNullOrEmpty(request.Password))
        {
            response.ErrorCode = ErrorInvalidPassword;
            await FTask.CompletedTask;
            return;
        }

        response.ErrorCode = 0;
        response.Token = $"{request.Account.Trim()}:{Guid.NewGuid():N}";
        await FTask.CompletedTask;
    }
}
