using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace FinPulse.Domain.Entities
{
    public class FinancialGoal : AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; } = string.Empty;

        public string GoalCode { get; set; } = string.Empty;
        public string GoalName { get; set; } = string.Empty;
        public string Category { get; set; } = "Emergency Fund";

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal TargetAmount { get; set; }

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal? ExpectedInflationPercent { get; set; }

        public DateTime TargetDate { get; set; } = DateTime.UtcNow.AddYears(1);
        public bool IsClosed { get; set; }
        public DateTime? ClosedOn { get; set; }

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal? AchievedAmount { get; set; }

        public string? Notes { get; set; }
    }
}
