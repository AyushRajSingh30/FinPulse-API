using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace taskmanager.Domain.Entities
{
    public class FinanceBudget : AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        [BsonElement("userId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; } = string.Empty;

        [BsonElement("category")]
        public string Category { get; set; } = string.Empty;

        [BsonElement("monthlyLimit")]
        public decimal MonthlyLimit { get; set; }

        [BsonElement("month")]
        public int Month { get; set; } = 0; // 0 for recurring monthly default, or 1-12 for specific month

        [BsonElement("year")]
        public int Year { get; set; } = 0; // 0 for any year, or specific year (e.g. 2026)
    }
}
