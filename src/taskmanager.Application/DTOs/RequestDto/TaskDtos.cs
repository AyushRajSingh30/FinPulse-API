using MongoDB.Bson.Serialization.Attributes;
using taskmanager.Domain.Enums;
using TaskStatus = taskmanager.Domain.Enums.TaskStatus;

namespace taskmanager.Application.DTOs.RequestDto
{
    public class ChecklistItemDto
    {
        public string? Id { get; set; }
        public string Text { get; set; } = string.Empty;
        public bool IsCompleted { get; set; } = false;
    }

    public class CreateTaskDto
    {
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public List<ChecklistItemDto>? Checklist { get; set; }
        public TaskStatus Status { get; set; } = TaskStatus.Pending;
        public TaskPriority Priority { get; set; } = TaskPriority.Medium;
        public string Color { get; set; } = "#ffffff";
        public List<string>? Labels { get; set; }
        public bool IsPinned { get; set; } = false;
        public DateTime? ReminderDate { get; set; }
    }

    public class UpdateTaskDto
    {
        public string? Title { get; set; }
        public string? Content { get; set; }
        public List<ChecklistItemDto>? Checklist { get; set; }
        public TaskStatus? Status { get; set; }
        public TaskPriority? Priority { get; set; }
        public string? Color { get; set; }
        public List<string>? Labels { get; set; }
        public bool? IsPinned { get; set; }
        public bool? IsArchived { get; set; }
        public DateTime? ReminderDate { get; set; }
    }

    public class TaskFilterDto
    {
        public string? SearchQuery { get; set; }
        public List<TaskStatus>? Statuses { get; set; }
        public List<TaskPriority>? Priorities { get; set; }
        public List<string>? Labels { get; set; }
        public bool? IsPinned { get; set; }
        public bool? IsArchived { get; set; }
        public DateTime? DueDateFrom { get; set; }
        public DateTime? DueDateTo { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 50;
    }
}
