using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace taskmanager.Domain.Entities
{
    public class ChecklistItem
    {
        [BsonElement("id")]
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        [BsonElement("text")]
        public string Text { get; set; } = string.Empty;

        [BsonElement("isCompleted")]
        public bool IsCompleted { get; set; } = false;
    }
}
