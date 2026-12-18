namespace FinPulse.Application.DTOs.RequestDto
{
    public class UserCompanyFilterDto
    {
        public bool? IsPrimary { get; set; }
        public string? UserId { get; set; }
        public string? CompanyId { get; set; }
    }
}

namespace B2Bhaarat.API.Models.FilterModels
{
    public class UserCompanyFilterDto : FinPulse.Application.DTOs.RequestDto.UserCompanyFilterDto
    {
    }
}
