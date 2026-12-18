using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace FinPulse.Domain.Entities
{
    public class GoalCategoryItem : AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        [BsonRepresentation(BsonType.ObjectId)]
        public string? UserId { get; set; }

        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsCustom { get; set; }
    }
}
