using taskmanager.Domain.Enums;

namespace taskmanager.Application.DTOs.RequestDto
{
    public class UserFilterDto
    {
        public string? SearchQuery { get; set; }
        public UserRole? Role { get; set; }
        public UserStatus? Status { get; set; }
        public string? CompanyId { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }
}
