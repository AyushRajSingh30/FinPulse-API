using taskmanager.Domain.Enums;

namespace taskmanager.Application.DTOs.RequestDto
{
    public class FieldChangeDto
    {
        public string FieldName { get; set; } = string.Empty;
        public string? OldValue { get; set; }
        public string? NewValue { get; set; }
    }

    public class CreateTimelineEventDto
    {
        public EntityType EntityType { get; set; }
        public string? EntityId { get; set; }
        public string? DocumentId { get; set; }
        public string EntityName { get; set; } = string.Empty;
        public TimelineAction Action { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? PerformedByUserId { get; set; }
        public string PerformedByName { get; set; } = string.Empty;
        public string PerformedByEmail { get; set; } = string.Empty;
        public string? CompanyId { get; set; }
        public List<FieldChangeDto>? Changes { get; set; }
        public Dictionary<string, string>? Metadata { get; set; }
    }

    public class TimelineFilterDto
    {
        public EntityType? EntityType { get; set; }
        public string? EntityId { get; set; }
        public string? DocumentId { get; set; }
        public TimelineAction? Action { get; set; }
        public string? PerformedByUserId { get; set; }
        public string? CompanyId { get; set; }
        public string? SearchQuery { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 50;
    }
}
