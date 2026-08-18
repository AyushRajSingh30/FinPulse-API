using leadtracker.Domain.Enums;

namespace leadtracker.Application.DTOs.Common
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class AuthUserDto
    {
        public string UserId { get; set; } = string.Empty;
        public string CompanyId { get; set; } = string.Empty;
        public UserRole Role { get; set; }
    }
}
