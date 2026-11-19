using System.Runtime.CompilerServices;
using Fantasy;
using Fantasy.Network;

namespace Entity.Accounts;

public sealed class AccountSession : Fantasy.Entitas.Entity
{
    private static readonly ConditionalWeakTable<Scene, Dictionary<long, HashSet<Session>>> OnlineSessions = new();

    public long AccountId { get; private set; }
    public string Token { get; set; } = string.Empty;
    public bool IsAuthenticating { get; set; }

    public void Bind(long accountId)
    {
        AccountId = accountId;
        var accounts = OnlineSessions.GetOrCreateValue(Scene);
        if (!accounts.TryGetValue(accountId, out var sessions))
        {
            sessions = new HashSet<Session>();
            accounts.Add(accountId, sessions);
        }
        sessions.Add((Session)Parent);
    }

    public void Unbind()
    {
        if (AccountId != 0 && OnlineSessions.TryGetValue(Scene, out var accounts)
            && accounts.TryGetValue(AccountId, out var sessions))
        {
            sessions.Remove((Session)Parent);
            if (sessions.Count == 0)
                accounts.Remove(AccountId);
        }
        AccountId = 0;
        Token = string.Empty;
    }

    public static Session[] GetOnlineSessions(Scene scene, long accountId)
    {
        return OnlineSessions.TryGetValue(scene, out var accounts) && accounts.TryGetValue(accountId, out var sessions)
            ? sessions.ToArray()
            : Array.Empty<Session>();
    }

    public override void Dispose()
    {
        Unbind();
        IsAuthenticating = false;
        base.Dispose();
    }
}
