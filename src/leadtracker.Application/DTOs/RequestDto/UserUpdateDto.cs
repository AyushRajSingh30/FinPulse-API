using leadtracker.Domain.Common;
using leadtracker.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace leadtracker.Application.DTOs.RequestDto
{
    public class UserUpdateDto
    {
        [Required(ErrorMessage = AppMessage.FirstNameRequired)]
        public string FName { get; set; } = string.Empty;

        [Required(ErrorMessage = AppMessage.LastNameRequired)]
        public string LName { get; set; } = string.Empty;

        [Required(ErrorMessage = AppMessage.EmailRequired)]
        [EmailAddress(ErrorMessage = AppMessage.InvalidEmailFormat)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Role is required.")]
        public UserRole Role { get; set; }

        [Required(ErrorMessage = "Status is required.")]
        public UserStatus Status { get; set; }

        public string? PhoneCode { get; set; }
        public string? PhoneNumber { get; set; }
    }
}
