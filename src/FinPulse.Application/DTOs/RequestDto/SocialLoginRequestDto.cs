using FinPulse.Domain.Enums;

namespace FinPulse.Application.DTOs.RequestDto
{
    public class SocialLoginRequestDto
    {
        public AuthProvider Provider { get; set; }

        public string IdToken { get; set; }
    }
}
