using MongoDB.Bson.Serialization.Attributes;

namespace Entity.Accounts;

public sealed class AccountDocument
{
    [BsonId]
    public long Id { get; set; }
    public string Account { get; set; } = string.Empty;
    public string NormalizedAccount { get; set; } = string.Empty;
    public byte[] PasswordSalt { get; set; } = [];
    public byte[] PasswordHash { get; set; } = [];
    public int PasswordIterations { get; set; }
    public string Nickname { get; set; } = string.Empty;
    public int Level { get; set; } = 1;
    public long Experience { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
