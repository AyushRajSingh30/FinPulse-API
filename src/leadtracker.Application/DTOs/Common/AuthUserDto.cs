using leadtracker.Domain.Enums;

namespace leadtracker.Application.DTOs.Common
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class AuthUserDto
    {
        public string UserId { get; set; }
        public UserRole Role { get; set; }
    }
}
