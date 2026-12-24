using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using FinPulse.Domain.Enums;

namespace FinPulse.Domain.Entities
{
    public class InvestmentTransaction : AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; } = string.Empty;

        [BsonRepresentation(BsonType.ObjectId)]
        public string InvestmentId { get; set; } = string.Empty;

        public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
        public InvestmentTransactionType TransactionType { get; set; } = InvestmentTransactionType.SIP;

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal Amount { get; set; }

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal? Units { get; set; }

        public string? IdempotencyKey { get; set; }
        public string? Notes { get; set; }
    }
}
