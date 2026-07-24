using leadtracker.Api.Model.Enum;

namespace leadtracker.Api.Model.RequestDto
{
    public class SocialLoginRequestDto
    {
        public AuthProvider Provider { get; set; }

        public string IdToken { get; set; }
    }
}
