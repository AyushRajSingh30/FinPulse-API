using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using taskmanager.Domain.Enums;

namespace taskmanager.Domain.Entities
{
    public class FinanceTransaction : AuditableEntity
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
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.UPI;

        [BsonElement("creditCardId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? CreditCardId { get; set; }

        [BsonElement("description")]
        public string Description { get; set; } = string.Empty;

        [BsonElement("transactionDate")]
        public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
    }
}
