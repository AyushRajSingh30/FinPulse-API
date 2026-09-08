namespace taskmanager.Application.DTOs.RequestDto
{
    public class CreateLabelDto
    {
        public string Name { get; set; } = string.Empty;
        public string Color { get; set; } = "#e0e7ff";
        public bool IsPinned { get; set; } = false;
    }

    public class UpdateLabelDto
    {
        public string? Name { get; set; }
        public string? Color { get; set; }
        public bool? IsPinned { get; set; }
        public bool? IsArchived { get; set; }
    }

    public class LabelFilterDto
    {
        public string? SearchQuery { get; set; }
        public bool? IsArchived { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }
}
