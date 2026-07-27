using leadtracker.Domain.Enums;

namespace leadtracker.Application.DTOs.RequestDto
{
    public class CompanyFilterDto
    {
        public string? SearchQuery { get; set; }
        public CompanyStatus? Status { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }
}
