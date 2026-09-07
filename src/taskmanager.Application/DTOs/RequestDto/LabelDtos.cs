namespace taskmanager.Application.DTOs.RequestDto
{
    public class CreateLabelDto
    {
        public string Name { get; set; } = string.Empty;
        public string Color { get; set; } = "#e0e7ff";
    }

    public class UpdateLabelDto
    {
        public string? Name { get; set; }
        public string? Color { get; set; }
    }

    public class LabelFilterDto
    {
        public string? SearchQuery { get; set; }
    }
}
