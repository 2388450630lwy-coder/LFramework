using MongoDB.Bson.Serialization.Attributes;

namespace Entity.Accounts;

public sealed class AccountDocument
{
    [BsonId]
    public long Id { get; set; }
    public string Account { get; set; } = string.Empty;
    public string NormalizedAccount { get; set; } = string.Empty;
    public string Nickname { get; set; } = string.Empty;
    public int Level { get; set; } = 1;
    public long Experience { get; set; }
    public int AvatarId { get; set; }
    public int AvatarFrameId { get; set; }
    public List<PlayerItemDocument> Items { get; set; } = new();
    public List<PlayerAppearanceDocument> Appearances { get; set; } = new();
    public long InventoryVersion { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
