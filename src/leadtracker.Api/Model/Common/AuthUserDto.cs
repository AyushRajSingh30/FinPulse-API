using leadtracker.Api.Model.Enum;

namespace leadtracker.Api.Model.Common
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class AuthUserDto
    {
        public string UserId { get; set; }
        public UserRole Role { get; set; }
    }
}
