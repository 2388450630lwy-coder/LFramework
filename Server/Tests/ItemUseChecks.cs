using System.Text.Json;
using System.Text.Json.Nodes;
using cfg;
using Entity.Accounts;
using Hotfix.Items;

internal static class ItemUseChecks
{
    public static void Run(string tablesDirectory)
    {
        var config = JsonNode.Parse(File.ReadAllText(Path.Combine(tablesDirectory, "tbitem.json")))!.AsArray();
        config.Single(row => row!["Id"]!.GetValue<int>() == 2003)!["DurationSeconds"] = 7 * 24 * 60 * 60;
        var table = new TbItem(JsonSerializer.SerializeToElement(config));
        var service = new ItemUseService(table);
        const long nowUtc = 1_800_000_000;
        const long day = 24 * 60 * 60;
        const long week = 7 * day;
        var avatar = new PlayerItemDocument { ItemId = 2003, Count = 1 };
        var frame = new PlayerItemDocument { ItemId = 2008, Count = 1 };
        var potion = new PlayerItemDocument { ItemId = 3001, Count = 2 };
        var account = new AccountDocument
        {
            AvatarId = 1001,
            AvatarFrameId = 1001,
            Items = [avatar, frame, potion, new PlayerItemDocument { ItemId = 4001, Count = 1 }]
        };

        Check(service.TryUse(account, avatar.ItemId, 0, nowUtc) == ItemUseResult.InvalidCount, "zero count");
        Check(service.TryUse(account, int.MaxValue, 1, nowUtc) == ItemUseResult.UnknownItem, "unknown item");
        Check(service.TryUse(account, 4001, 1, nowUtc) == ItemUseResult.NotUsable, "item permission");
        Check(service.TryUse(account, 2004, 1, nowUtc) == ItemUseResult.InsufficientItems, "missing ownership");
        Check(service.TryUse(account, avatar.ItemId, 2, nowUtc) == ItemUseResult.InsufficientItems, "insufficient count");
        Check(service.TryUse(account, potion.ItemId, 1, nowUtc) == ItemUseResult.NoHandler, "missing type handler");
        Check(avatar.Count == 1 && frame.Count == 1 && potion.Count == 2 && account.Appearances.Count == 0,
            "failed uses preserve player state");

        Check(service.TryUse(account, avatar.ItemId, 1, nowUtc) == ItemUseResult.Success
            && account.Appearances.Single(appearance => appearance.ItemId == avatar.ItemId).ExpiresAtUtc == nowUtc + week,
            "unlock timed avatar from the use time");
        Check(service.TryUse(account, frame.ItemId, 1, nowUtc) == ItemUseResult.Success
            && account.Appearances.Single(appearance => appearance.ItemId == frame.ItemId).ExpiresAtUtc == 0,
            "unlock permanent avatar frame");
        Check(service.TryUse(account, frame.ItemId, 1, nowUtc) == ItemUseResult.AlreadyUnlocked,
            "reject duplicate permanent unlock");
        Check(account.AvatarId == 1001 && account.AvatarFrameId == 1001 && account.Items.Count == 2,
            "unlocking removes consumed tickets and preserves equipped appearances");

        var timed = new PlayerItemDocument { ItemId = 2003, Count = 3 };
        account.Items = [timed];
        account.Appearances.Clear();
        Check(service.TryUse(account, timed.ItemId, 1, nowUtc) == ItemUseResult.Success,
            "first timed ticket succeeds");
        var entitlement = account.Appearances.Single();
        Check(timed.Count == 2 && entitlement.ExpiresAtUtc == nowUtc + week,
            "first ticket consumes inventory and starts the duration in appearance ownership");
        long renewalTime = nowUtc + 4 * day;
        Check(service.TryUse(account, timed.ItemId, 3, renewalTime) == ItemUseResult.InsufficientItems
            && timed.Count == 2 && entitlement.ExpiresAtUtc == nowUtc + week,
            "failed batch preserves tickets and expiry");
        Check(service.TryUse(account, timed.ItemId, 2, renewalTime) == ItemUseResult.Success
            && account.Items.Count == 0 && entitlement.ExpiresAtUtc == renewalTime + 17 * day,
            "two seven-day tickets extend three remaining days to seventeen");
        timed.Count = 1;
        account.Items.Add(timed);
        long afterExpiry = entitlement.ExpiresAtUtc + 1;
        Check(service.TryUse(account, timed.ItemId, 1, afterExpiry) == ItemUseResult.Success
            && account.Items.Count == 0 && entitlement.ExpiresAtUtc == afterExpiry + week,
            "renewal after expiry starts a new term");
        Console.WriteLine("PASS: item use validation, appearance unlocks, batch consumption and expiry stacking");
    }

    private static void Check(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException($"Item use check failed: {description}");
    }
}
