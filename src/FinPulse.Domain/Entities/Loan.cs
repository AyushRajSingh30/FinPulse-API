using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using FinPulse.Domain.Enums;

namespace FinPulse.Domain.Entities
{
    public class Loan : AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; } = string.Empty;

        public string LoanCode { get; set; } = string.Empty;
        public string LoanName { get; set; } = string.Empty;
        public string Lender { get; set; } = string.Empty;
        public LoanCategory Category { get; set; } = LoanCategory.FamilyLoan;
        public DateTime StartDate { get; set; } = DateTime.UtcNow;

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal OpeningBalance { get; set; }

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal TotalBorrowed { get; set; }

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal TotalRepaid { get; set; }

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal RemainingBalance { get; set; }

        public LoanInterestType InterestType { get; set; } = LoanInterestType.None;
        public int? TenureMonths { get; set; }

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal TotalPayable { get; set; }

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal RemainingPrincipal { get; set; }

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal TotalInterestPaid { get; set; }

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal WaivedAmount { get; set; }

        public bool IsCustomTotalPayable { get; set; }

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal? InterestRate { get; set; }

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal? MonthlyEmi { get; set; }

        public DateTime? DueDate { get; set; }
        public LoanStatus Status { get; set; } = LoanStatus.Active;
        public string? Notes { get; set; }
    }
}
