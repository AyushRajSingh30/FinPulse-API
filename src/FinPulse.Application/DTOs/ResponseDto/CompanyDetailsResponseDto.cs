using FinPulse.Domain.Entities;

namespace FinPulse.Application.DTOs.ResponseDto
{
    public class CompanyDetailsResponseDto
    {
        public Company? Company { get; set; }
        public UserDetailDto? PrimaryUser { get; set; }
    }
}
