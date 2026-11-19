using System.Text.Json;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Driver;

namespace Game.Tools.DatabaseBrowser;

internal static class Program
{
    private static async Task Main()
    {
        Request request = JsonSerializer.Deserialize<Request>(await Console.In.ReadToEndAsync())
            ?? throw new InvalidOperationException("缺少查询请求。");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        MongoClientSettings settings = MongoClientSettings.FromConnectionString(request.Connection);
        settings.ServerSelectionTimeout = TimeSpan.FromSeconds(5);
        settings.ConnectTimeout = TimeSpan.FromSeconds(5);
        settings.SocketTimeout = TimeSpan.FromSeconds(10);
        using var client = new MongoClient(settings);
        object result = await ExecuteAsync(client, request, timeout.Token);
        Console.WriteLine("DATABASE_RESULT:" + JsonSerializer.Serialize(result));
    }

    private static async Task<object> ExecuteAsync(MongoClient client, Request request, CancellationToken token)
    {
        if (request.Operation == "databases")
        {
            using var cursor = await client.ListDatabaseNamesAsync(cancellationToken: token);
            return new { Names = (await cursor.ToListAsync(token)).Order().ToArray() };
        }

        IMongoDatabase database = client.GetDatabase(request.Database);
        if (request.Operation == "collections")
        {
            using var cursor = await database.ListCollectionNamesAsync(cancellationToken: token);
            return new { Names = (await cursor.ToListAsync(token)).Order().ToArray() };
        }

        if (request.Operation == "clearAccounts")
        {
            if (string.IsNullOrWhiteSpace(request.Database))
                throw new InvalidOperationException("缺少数据库名。");

            var accounts = database.GetCollection<BsonDocument>("Accounts");
            DeleteResult deleted = await accounts.DeleteManyAsync(FilterDefinition<BsonDocument>.Empty, token);
            return new { DeletedCount = deleted.DeletedCount };
        }

        if (request.Operation != "find")
            throw new InvalidOperationException("不支持的操作。");
        if (request.Skip < 0 || request.Limit is < 1 or > 100)
            throw new ArgumentOutOfRangeException(nameof(request.Limit), "分页范围应为 1–100。");

        BsonDocument filter = BsonDocument.Parse(request.Filter);
        BsonDocument sort = BsonDocument.Parse(request.Sort);
        BsonDocument projection = BsonDocument.Parse(request.Projection);
        var collection = database.GetCollection<BsonDocument>(request.Collection);
        var options = new FindOptions { MaxTime = TimeSpan.FromSeconds(10) };
        var query = collection.Find(filter, options).Sort(sort).Skip(request.Skip).Limit(request.Limit + 1);
        if (projection.ElementCount > 0)
            query = query.Project<BsonDocument>(projection);
        List<BsonDocument> documents = await query.ToListAsync(token);
        var jsonSettings = new JsonWriterSettings { Indent = true, OutputMode = JsonOutputMode.RelaxedExtendedJson };
        return new
        {
            HasMore = documents.Count > request.Limit,
            Documents = documents.Take(request.Limit).Select(document => document.ToJson(jsonSettings)).ToArray()
        };
    }

    private sealed class Request
    {
        public string Operation { get; set; } = "databases";
        public string Connection { get; set; } = "mongodb://127.0.0.1:27017";
        public string Database { get; set; } = "";
        public string Collection { get; set; } = "";
        public string Filter { get; set; } = "{}";
        public string Sort { get; set; } = "{\"_id\":1}";
        public string Projection { get; set; } = "{}";
        public int Skip { get; set; }
        public int Limit { get; set; } = 20;
    }
}
