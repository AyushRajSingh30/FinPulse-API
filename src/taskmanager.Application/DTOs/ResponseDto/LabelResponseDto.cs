using MongoDB.Bson.Serialization.Attributes;

namespace taskmanager.Application.DTOs.ResponseDto
{
    [BsonIgnoreExtraElements]
    public class LabelResponseDto
    {
        [BsonId]
        [BsonElement("_id")]
        public string Id { get; set; } = string.Empty;

        [BsonElement("companyId")]
        public string? CompanyId { get; set; }

        [BsonElement("name")]
        public string Name { get; set; } = string.Empty;

        [BsonElement("color")]
        public string Color { get; set; } = "#e0e7ff";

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
