using Entity.Accounts;
using Fantasy;
using Fantasy.Network;
using Fantasy.Network.Interface;
using Hotfix.Accounts;
using MongoDB.Driver;
using ErrorCodes = cfg.ErrorCodes;
using ItemType = cfg.ItemType;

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
                response.ErrorCode = ErrorCodes.ErrorServerStopping;
                return;
            }
            await operation(session, request, response);
        }
        catch (Exception error)
        {
            response.ErrorCode = error is MongoException or TimeoutException
                ? ErrorCodes.ErrorDatabaseUnavailable : ErrorCodes.ErrorInternalError;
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

    public static void PushPlayerChanged(Scene scene, AccountDocument account, Session? requester = null)
    {
        foreach (var session in AccountSession.GetOnlineSessions(scene, account.Id))
        {
            if (session == requester)
                continue;

            var message = G2C_PlayerSync.Create();
            message.Player = ToProfile(account);
            session.Send(message);
        }
    }

    public static PlayerProfile ToProfile(AccountDocument account)
    {
        long nowUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var profile = PlayerProfile.Create();
        profile.PlayerId = account.Id;
        profile.Nickname = account.Nickname;
        profile.Level = account.Level;
        profile.Experience = account.Experience;
        (profile.AvatarId, profile.AvatarFrameId) = PlayerInitialData.GetActiveAppearance(account, nowUtc);
        profile.ServerTimeUtc = nowUtc;
        var appearances = account.Appearances.Where(item => !item.IsExpired(nowUtc)).ToDictionary(item => item.ItemId);
        foreach (var item in account.Items)
        {
            bool isTicket = PlayerInitialData.GetItemDefinition(item.ItemId)?.ItemType is
                ItemType.Avatar or ItemType.AvatarFrame;
            appearances.Remove(item.ItemId, out var appearance);
            var playerItem = AddProfileItem(profile, item.ItemId, appearance == null ? item.Count : 1,
                appearance?.ExpiresAtUtc ?? 0);
            playerItem.IsAppearanceUnlockPending = isTicket && appearance == null;
            playerItem.AppearanceTicketCount = isTicket ? item.Count : 0;
        }
        foreach (var appearance in appearances.Values)
            AddProfileItem(profile, appearance.ItemId, 1, appearance.ExpiresAtUtc);
        return profile;
    }

    private static PlayerItem AddProfileItem(PlayerProfile profile, int itemId, long count, long expiresAtUtc)
    {
        var item = PlayerItem.Create();
        item.ItemId = itemId;
        item.Count = count;
        item.ExpiresAtUtc = expiresAtUtc;
        profile.Items.Add(item);
        return item;
    }
}
