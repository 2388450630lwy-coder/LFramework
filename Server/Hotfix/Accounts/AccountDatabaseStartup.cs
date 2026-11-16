using Fantasy;
using Fantasy.Platform.Net;
using MongoDB.Driver;

namespace Hotfix.Accounts;

public sealed class AccountDatabaseStartup : IEntryInitializeHook
{
    public async Task OnInitialize()
    {
        PlayerInitialData.Initialize(Path.Combine(AppContext.BaseDirectory, "Config", "Tables"));
        foreach (var world in WorldConfigData.Instance.List)
        {
            var config = world.Default;
            if (config == null || string.IsNullOrWhiteSpace(config.DbConnection))
            {
                throw new InvalidOperationException($"World {world.Id} requires a MongoDB database for accounts.");
            }

            // Validate connectivity and the unique index before Gate starts accepting connections.
            using var client = new MongoClient(config.DbConnection);
            await new AccountRepository(client.GetDatabase(config.DbName)).InitializeAsync();
        }
    }
}
