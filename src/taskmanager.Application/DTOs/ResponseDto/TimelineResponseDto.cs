using taskmanager.Domain.Enums;
using taskmanager.Application.DTOs.RequestDto;

namespace taskmanager.Application.DTOs.ResponseDto
{
    public class TimelineResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public EntityType EntityType { get; set; }
        public string EntityTypeDisplay => EntityType.ToString();
        public string? EntityId { get; set; }
        public string? DocumentId { get; set; }
        public string EntityName { get; set; } = string.Empty;
        public TimelineAction Action { get; set; }
        public string ActionDisplay => Action.ToString();
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? PerformedByUserId { get; set; }
        public string PerformedByName { get; set; } = string.Empty;
        public string PerformedByEmail { get; set; } = string.Empty;
        public string? CompanyId { get; set; }
        public List<FieldChangeDto> Changes { get; set; } = new();
        public Dictionary<string, string> Metadata { get; set; } = new();
        public DateTime CreatedOn { get; set; }
    }

    public class TimelineListDto
    {
        public List<TimelineResponseDto> Items { get; set; } = new();
        public long TotalCount { get; set; }
        public int TotalPages { get; set; }
        public int PageIndex { get; set; }
        public int PageSize { get; set; }
    }
}
