using Entity.Accounts;
using Fantasy;
using Fantasy.Network;
using Fantasy.Network.Interface;
using Hotfix.Accounts;
using MongoDB.Driver;

namespace Hotfix.Network;

public static class AccountRpc
{
    public static async Task RunAsync<TRequest, TResponse>(Session session, TRequest request, TResponse response,
        Action reply, Func<Session, TRequest, TResponse, Task> operation)
        where TRequest : IRequest
        where TResponse : IResponse
    {
        bool isAccepted = AccountOperations.TryBegin();
        try
        {
            if (!isAccepted)
            {
                response.ErrorCode = AccountError.ServerStopping;
                return;
            }
            await operation(session, request, response);
        }
        catch (Exception error)
        {
            response.ErrorCode = error is MongoException or TimeoutException
                ? AccountError.DatabaseUnavailable : AccountError.InternalError;
            Log.Error($"Account RPC failed. OpCode={request.OpCode()}, ErrorType={error.GetType().Name}");
        }
        finally
        {
            try
            {
                reply();
            }
            finally
            {
                if (isAccepted)
                {
                    AccountOperations.Complete();
                }
            }
        }
    }

    public static AccountRepository GetRepository(Session session)
    {
        return new AccountRepository((IMongoDatabase)session.Scene.World.Database.GetDatabaseInstance);
    }

    public static PlayerProfile ToProfile(AccountDocument account)
    {
        var profile = PlayerProfile.Create();
        profile.PlayerId = account.Id;
        profile.Nickname = account.Nickname;
        profile.Level = account.Level;
        profile.Experience = account.Experience;
        profile.AvatarId = account.AvatarId;
        profile.AvatarFrameId = account.AvatarFrameId;
        foreach (var item in account.Items)
        {
            var playerItem = PlayerItem.Create();
            playerItem.ItemId = item.ItemId;
            playerItem.Count = item.Count;
            profile.Items.Add(playerItem);
        }
        return profile;
    }
}
