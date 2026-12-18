using FinPulse.Domain.Common;
using System.ComponentModel.DataAnnotations;

namespace FinPulse.Application.DTOs.RequestDto
{
    public class LoginRequestDto
    {
        [Required(ErrorMessage = AppMessage.EmailRequired)]
        [EmailAddress(ErrorMessage = AppMessage.InvalidEmailFormat)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = AppMessage.PasswordRequired)]
        public string Password { get; set; } = string.Empty;
    }
}
