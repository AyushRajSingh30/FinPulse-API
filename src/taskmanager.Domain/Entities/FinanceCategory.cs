using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using taskmanager.Domain.Enums;

namespace taskmanager.Domain.Entities
{
    public class FinanceCategory : AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        [BsonElement("userId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? UserId { get; set; } // Null for default system categories

        [BsonElement("name")]
        public string Name { get; set; } = string.Empty;

        [BsonElement("type")]
        public FinanceTransactionType Type { get; set; } = FinanceTransactionType.Expense;

        [BsonElement("group")]
        public string Group { get; set; } = "Needs"; // Needs, Lifestyle, Financial, Other

        [BsonElement("subCategories")]
        public List<string> SubCategories { get; set; } = new();

        [BsonElement("icon")]
        public string? Icon { get; set; }

        [BsonElement("color")]
        public string? Color { get; set; }

        [BsonElement("isCustom")]
        public bool IsCustom { get; set; } = false;
    }
}
