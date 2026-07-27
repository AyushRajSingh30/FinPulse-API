using leadtracker.Domain.Common;
using System.ComponentModel.DataAnnotations;

namespace leadtracker.Application.DTOs.RequestDto
{
    public class ResetPasswordRequestDto
    {
        [Required(ErrorMessage = AppMessage.EmailRequired)]
        [EmailAddress(ErrorMessage = AppMessage.InvalidEmailFormat)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = AppMessage.PasswordRequired)]
        [MinLength(6, ErrorMessage = AppMessage.PasswordMinLength)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = AppMessage.OtpRequired)]
        [RegularExpression(@"^\d{6}$", ErrorMessage = AppMessage.OtpLength)]
        public string OtpCode { get; set; } = string.Empty;
    }
}
