using leadtracker.Api.Model.Enum;

namespace LeadTracker.Model.RequestDto
{
    public class CompanyFilterDto
    {
        public string? SearchQuery { get; set; }
        public CompanyStatus? Status { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }
}
