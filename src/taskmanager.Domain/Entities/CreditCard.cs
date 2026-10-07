using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace taskmanager.Domain.Entities
{
    public class CreditCard : AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        [BsonElement("userId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; } = string.Empty;

        [BsonElement("cardName")]
        public string CardName { get; set; } = string.Empty;

        [BsonElement("bankName")]
        public string BankName { get; set; } = string.Empty;

        [BsonElement("creditLimit")]
        public decimal CreditLimit { get; set; }

        [BsonElement("billingDate")]
        public int BillingDate { get; set; }

        [BsonElement("dueDate")]
        public int DueDate { get; set; }

        [BsonElement("color")]
        public string Color { get; set; } = "#1e293b";

        [BsonElement("isActive")]
        public bool IsActive { get; set; } = true;
    }
}
