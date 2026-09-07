namespace taskmanager.Application.DTOs.ResponseDto
{
    public class LabelResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string? CompanyId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Color { get; set; } = "#e0e7ff";
        public DateTime CreatedOn { get; set; }
        public DateTime ModifiedOn { get; set; }
    }
}
