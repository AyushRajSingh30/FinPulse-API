using leadtracker.Domain.Enums;

namespace leadtracker.Application.DTOs.RequestDto
{
    public class SocialLoginRequestDto
    {
        public AuthProvider Provider { get; set; }

        public string IdToken { get; set; }
    }
}
