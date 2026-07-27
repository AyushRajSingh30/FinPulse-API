using System;

namespace leadtracker.Application.DTOs.ResponseDto
{
    public class LoginResponseDto
    {
        public bool IsTwoFactorRequired { get; set; }
        public string? Token { get; set; }
        public DateTime? ValidTo { get; set; }
        public string? RefreshToken { get; set; }
    }
}
