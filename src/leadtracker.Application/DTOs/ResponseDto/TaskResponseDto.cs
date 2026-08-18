using leadtracker.Application.DTOs.RequestDto;
using leadtracker.Domain.Enums;
using TaskStatus = leadtracker.Domain.Enums.TaskStatus;

namespace leadtracker.Application.DTOs.ResponseDto
{
    public class TaskResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string? UserId { get; set; }
        public string? CompanyId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public List<ChecklistItemDto> Checklist { get; set; } = new();
        public TaskStatus Status { get; set; } = TaskStatus.Pending;
        public TaskPriority Priority { get; set; } = TaskPriority.Medium;
        public string Color { get; set; } = "#ffffff";
        public List<string> Labels { get; set; } = new();
        public bool IsPinned { get; set; } = false;
        public bool IsArchived { get; set; } = false;
        public DateTime? ReminderDate { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime CreatedOn { get; set; }
        public DateTime ModifiedOn { get; set; }
    }
}
