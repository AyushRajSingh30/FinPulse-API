using enterpriseCore.Api.Model.Enum;

namespace enterpriseCore.Api.Model.RequestDto
{
    public class SocialLoginRequestDto
    {
        public AuthProvider Provider { get; set; }

        public string IdToken { get; set; }
    }
}
