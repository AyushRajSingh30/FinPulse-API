using enterpriseCore.Api.Model.Enum;

namespace enterpriseCore.Api.Model.Common
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class AuthUserDto
    {
        public string UserId { get; set; }
        public UserRole Role { get; set; }
    }
}
