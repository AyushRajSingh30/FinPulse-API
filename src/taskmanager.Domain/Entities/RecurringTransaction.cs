using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using taskmanager.Domain.Enums;

namespace taskmanager.Domain.Entities
{
    public class RecurringTransaction : AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        [BsonElement("userId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; } = string.Empty;

        [BsonElement("amount")]
        public decimal Amount { get; set; }

        [BsonElement("transactionType")]
        public FinanceTransactionType TransactionType { get; set; } = FinanceTransactionType.Expense;

        [BsonElement("category")]
        public string Category { get; set; } = string.Empty;

        [BsonElement("subCategory")]
        public string? SubCategory { get; set; }

        [BsonElement("paymentMethod")]
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.BankTransfer;

        [BsonElement("creditCardId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? CreditCardId { get; set; }

        [BsonElement("description")]
        public string Description { get; set; } = string.Empty;

        [BsonElement("frequency")]
        public RecurringFrequency Frequency { get; set; } = RecurringFrequency.Monthly;

        [BsonElement("startDate")]
        public DateTime StartDate { get; set; }

        [BsonElement("endDate")]
        public DateTime? EndDate { get; set; }

        [BsonElement("isActive")]
        public bool IsActive { get; set; } = true;

        [BsonElement("lastProcessedDate")]
        public DateTime? LastProcessedDate { get; set; }
    }
}
