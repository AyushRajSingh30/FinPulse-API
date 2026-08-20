using taskmanager.Domain.Enums;

namespace taskmanager.Application.DTOs.RequestDto
{
    public class SocialLoginRequestDto
    {
        public AuthProvider Provider { get; set; }

        public string IdToken { get; set; }
    }
}
