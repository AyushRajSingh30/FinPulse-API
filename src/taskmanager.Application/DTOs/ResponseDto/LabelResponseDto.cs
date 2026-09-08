using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace taskmanager.Application.DTOs.ResponseDto
{
    [BsonIgnoreExtraElements]
    public class LabelResponseDto
    {
        [BsonId]
        [BsonElement("_id")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [BsonElement("name")]
        public string Name { get; set; } = string.Empty;

        [BsonElement("color")]
        public string Color { get; set; } = "#e0e7ff";

        [BsonElement("isPinned")]
        public bool IsPinned { get; set; } = false;

        [BsonElement("isArchived")]
        public bool IsArchived { get; set; } = false;

        [BsonElement("createdOn")]
        public DateTime CreatedOn { get; set; }

        [BsonElement("modifiedOn")]
        public DateTime ModifiedOn { get; set; }

        [BsonElement("totalTasks")]
        public int TotalTasks { get; set; }

        [BsonElement("activeTasks")]
        public int ActiveTasks { get; set; }

        [BsonElement("completedTasks")]
        public int CompletedTasks { get; set; }
    }
}
