using taskmanager.Domain.Enums;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using TaskStatus = taskmanager.Domain.Enums.TaskStatus;

namespace taskmanager.Domain.Entities
{
    public class TaskItem : AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        [BsonElement("userId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? UserId { get; set; }

        [BsonElement("companyId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? CompanyId { get; set; }

        [BsonElement("title")]
        public string Title { get; set; } = string.Empty;

        [BsonElement("content")]
        public string Content { get; set; } = string.Empty;

        [BsonElement("checklist")]
        public List<ChecklistItem> Checklist { get; set; } = new();

        [BsonElement("status")]
        public TaskStatus Status { get; set; } = TaskStatus.Pending;

        [BsonElement("priority")]
        public TaskPriority Priority { get; set; } = TaskPriority.Medium;

        [BsonElement("color")]
        public string Color { get; set; } = "#ffffff";

        [BsonElement("labels")]
        public List<string> Labels { get; set; } = new();

        [BsonElement("isPinned")]
        public bool IsPinned { get; set; } = false;

        [BsonElement("isArchived")]
        public bool IsArchived { get; set; } = false;

        [BsonElement("reminderDate")]
        public DateTime? ReminderDate { get; set; }

        [BsonElement("completedAt")]
        public DateTime? CompletedAt { get; set; }
    }
}
