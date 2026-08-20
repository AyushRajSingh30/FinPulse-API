using taskmanager.Domain.Common;
using System.ComponentModel.DataAnnotations;

namespace taskmanager.Application.DTOs.RequestDto
{
    public class ResendOtpRequestDto
    {
        [Required(ErrorMessage = AppMessage.EmailRequired)]
        [EmailAddress(ErrorMessage = AppMessage.InvalidEmailFormat)]
        public string Email { get; set; } = string.Empty;
    }
}
