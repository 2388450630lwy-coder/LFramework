using Entity.Accounts;
using Fantasy;
using Fantasy.Async;
using Fantasy.Network;
using Fantasy.Network.Interface;
using Hotfix.Accounts;
using MongoDB.Driver;

namespace Hotfix.Network;

public sealed class C2G_RegisterHandler : MessageRPC<C2G_Register, G2C_Register>
{
    protected override async FTask Run(Session session, C2G_Register request, G2C_Register response, Action reply)
    {
        await AccountRpc.RunAsync(session, request, response, reply, RunAsync);
    }

    private async Task RunAsync(Session session, C2G_Register request, G2C_Register response)
    {
        response.ErrorCode = AccountValidation.ValidateCredentials(request.Account, request.Password, out string normalized);
        if (response.ErrorCode != 0)
        {
            return;
        }

        var repository = AccountRpc.GetRepository(session);
        var account = new AccountDocument
        {
            Id = session.Scene.EntityIdFactory.Create,
            Account = request.Account.Trim(),
            NormalizedAccount = normalized,
            Nickname = request.Account.Trim(),
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        await Task.Run(() => PasswordHasher.SetPassword(account, request.Password));
        try
        {
            await repository.InsertAsync(account);
            response.PlayerId = account.Id;
        }
        catch (MongoWriteException error) when (error.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            response.ErrorCode = AccountError.AccountAlreadyExists;
        }
    }
}
