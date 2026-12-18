using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace FinPulse.Domain.Entities
{
    public class NetWorthSnapshot : AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; } = string.Empty;

        public int Year { get; set; }
        public int Month { get; set; }
        public string Label { get; set; } = string.Empty;

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal TotalAssets { get; set; }

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal TotalLiabilities { get; set; }

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal NetWorth { get; set; }

        public DateTime CapturedAt { get; set; } = DateTime.UtcNow;
    }
}
