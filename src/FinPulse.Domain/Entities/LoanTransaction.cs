using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using FinPulse.Domain.Enums;

namespace FinPulse.Domain.Entities
{
    public class LoanTransaction : AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; } = string.Empty;

        [BsonRepresentation(BsonType.ObjectId)]
        public string LoanId { get; set; } = string.Empty;

        public string TransactionCode { get; set; } = string.Empty;
        public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
        public string Description { get; set; } = string.Empty;
        public LoanTransactionType TransactionType { get; set; } = LoanTransactionType.Repaid;

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal Amount { get; set; }

        public LoanPaymentType PaymentType { get; set; } = LoanPaymentType.EMI;

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal PrincipalComponent { get; set; }

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal InterestComponent { get; set; }

        public PaymentMethod PaymentMode { get; set; } = PaymentMethod.BankTransfer;
        public string? Notes { get; set; }
    }
}
