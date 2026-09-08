using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace taskmanager.Domain.Entities
{
    public class LabelItem : AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        [BsonElement("companyId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? CompanyId { get; set; }

        [BsonElement("name")]
        public string Name { get; set; } = string.Empty;

        [BsonElement("color")]
        public string Color { get; set; } = "#e0e7ff";

        [BsonElement("isPinned")]
        public bool IsPinned { get; set; } = false;

        [BsonElement("isArchived")]
        public bool IsArchived { get; set; } = false;
    }
}
