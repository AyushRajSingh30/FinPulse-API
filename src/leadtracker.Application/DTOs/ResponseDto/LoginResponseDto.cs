using System;
using System.Collections.Generic;

namespace leadtracker.Application.DTOs.ResponseDto
{
    public class LoginResponseDto
    {
        public bool IsTwoFactorRequired { get; set; }
        public string? Token { get; set; }
        public DateTime? ValidTo { get; set; }
        public string? RefreshToken { get; set; }
        public List<string> Permissions { get; set; } = new List<string>();
        public UserResponseDto? User { get; set; }
    }
}
