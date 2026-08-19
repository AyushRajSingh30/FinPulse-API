using leadtracker.Domain.Enums;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace leadtracker.Domain.Entities
{
    public class TimelineEvent : AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        [BsonElement("entityType")]
        public EntityType EntityType { get; set; }

        [BsonElement("entityId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? EntityId { get; set; }

        [BsonElement("documentId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? DocumentId { get; set; }

        [BsonElement("entityName")]
        public string EntityName { get; set; } = string.Empty;

        [BsonElement("action")]
        public TimelineAction Action { get; set; }

        [BsonElement("title")]
        public string Title { get; set; } = string.Empty;

        [BsonElement("description")]
        public string Description { get; set; } = string.Empty;

        [BsonElement("performedByName")]
        public string PerformedByName { get; set; } = string.Empty;

        [BsonElement("performedByEmail")]
        public string PerformedByEmail { get; set; } = string.Empty;

        [BsonElement("companyId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? CompanyId { get; set; }

        [BsonElement("changes")]
        public List<FieldChange> Changes { get; set; } = new();

        [BsonElement("metadata")]
        public Dictionary<string, string> Metadata { get; set; } = new();
    }

    public class FieldChange
    {
        [BsonElement("fieldName")]
        public string FieldName { get; set; } = string.Empty;

        [BsonElement("oldValue")]
        public string? OldValue { get; set; }

        [BsonElement("newValue")]
        public string? NewValue { get; set; }
    }
}
