using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace taskmanager.Domain.Entities
{
    public class NotepadNote : AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        [BsonElement("userId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; } = string.Empty;

        [BsonElement("title")]
        public string Title { get; set; } = "Untitled.txt";

        [BsonElement("content")]
        public string Content { get; set; } = string.Empty;

        [BsonElement("order")]
        public int Order { get; set; } = 0;

        [BsonElement("isArchived")]
        public bool IsArchived { get; set; } = false;
    }
}
