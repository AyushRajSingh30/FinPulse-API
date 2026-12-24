using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using FinPulse.Domain.Enums;

namespace FinPulse.Domain.Entities
{
    public class Investment : AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; } = string.Empty;

        public string InvestmentCode { get; set; } = string.Empty;
        public string InvestmentName { get; set; } = string.Empty;
        public string Institution { get; set; } = string.Empty;
        public AssetType AssetType { get; set; } = AssetType.FixedDeposit;
        public string? LinkedGoalId { get; set; }
        public DateTime InvestmentDate { get; set; } = DateTime.UtcNow;

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal PrincipalAmount { get; set; }

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal? MonthlyContribution { get; set; }

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal? InterestRate { get; set; }

        public int? TenureMonths { get; set; }
        public int? TenureDays { get; set; }
        public DateTime? MaturityDate { get; set; }

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal CurrentValue { get; set; }

        public bool IsVerifiedBalance { get; set; } = true;
        public bool AutoRecordMonthly { get; set; }
        public InvestmentStatus Status { get; set; } = InvestmentStatus.Active;
        public string ExternalProvider { get; set; } = "Manual";
        public string? ExternalSymbol { get; set; }
        public DateTime? LastSyncedAt { get; set; }
        public string? Notes { get; set; }
    }
}
