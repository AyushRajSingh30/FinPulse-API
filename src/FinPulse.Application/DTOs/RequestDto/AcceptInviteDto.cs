using FinPulse.Domain.Common;
using System.ComponentModel.DataAnnotations;

namespace FinPulse.Application.DTOs.RequestDto
{
    public class AcceptInviteDto
    {
        [Required]
        public string Token { get; set; }

        [Required]
        [MinLength(6, ErrorMessage = AppMessage.PasswordMinLength)]
        public string Password { get; set; }
    }
}
