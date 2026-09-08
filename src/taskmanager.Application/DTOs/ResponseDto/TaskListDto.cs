using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Domain.Enums;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using TaskStatus = taskmanager.Domain.Enums.TaskStatus;

namespace taskmanager.Application.DTOs.ResponseDto
{
    [BsonIgnoreExtraElements]
    public class TaskLabelDto
    {
        [BsonId]
        [BsonElement("_id")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        [BsonElement("name")]
        public string Name { get; set; } = string.Empty;
    }

    [BsonIgnoreExtraElements]
    public class TaskListDto
    {
        [BsonId]
        [BsonElement("_id")]
        public string Id { get; set; } = string.Empty;

        [BsonElement("title")]
        public string Title { get; set; } = string.Empty;

        [BsonElement("content")]
        public string Content { get; set; } = string.Empty;

        [BsonElement("checklist")]
        public List<ChecklistItemDto> Checklist { get; set; } = new();

        [BsonElement("status")]
        public TaskStatus Status { get; set; } = TaskStatus.Pending;

        [BsonElement("priority")]
        public TaskPriority Priority { get; set; } = TaskPriority.Medium;

        [BsonElement("color")]
        public string Color { get; set; } = "#ffffff";

        [BsonElement("labels")]
        public List<TaskLabelDto> Labels { get; set; } = new();

        [BsonElement("isPinned")]
        public bool IsPinned { get; set; } = false;

        [BsonElement("isArchived")]
        public bool IsArchived { get; set; } = false;

        [BsonElement("reminderDate")]
        public DateTime? ReminderDate { get; set; }

        [BsonElement("completedAt")]
        public DateTime? CompletedAt { get; set; }

        [BsonElement("createdOn")]
        public DateTime CreatedOn { get; set; }

        [BsonElement("modifiedOn")]
        public DateTime ModifiedOn { get; set; }
    }
}
