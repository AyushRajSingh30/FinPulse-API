using taskmanager.Domain.Entities;

namespace taskmanager.Application.DTOs.ResponseDto
{
    public class CompanyDetailsResponseDto
    {
        public Company? Company { get; set; }
        public UserDetailDto? PrimaryUser { get; set; }
    }
}
