using taskmanager.Domain.Common;
using taskmanager.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace taskmanager.Application.DTOs.RequestDto
{
    public class UserCreateDto
    {
        [Required(ErrorMessage = AppMessage.FirstNameRequired)]
        public string FName { get; set; } = string.Empty;

        [Required(ErrorMessage = AppMessage.LastNameRequired)]
        public string LName { get; set; } = string.Empty;

        [Required(ErrorMessage = AppMessage.EmailRequired)]
        [EmailAddress(ErrorMessage = AppMessage.InvalidEmailFormat)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = AppMessage.PasswordRequired)]
        [MinLength(6, ErrorMessage = AppMessage.PasswordMinLength)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = AppMessage.PhoneCodeRequired)]
        public string PhoneCode { get; set; } = string.Empty;

        [Required(ErrorMessage = AppMessage.PhoneNumberRequired)]
        public string PhoneNumber { get; set; } = string.Empty;

        public string? Designation { get; set; } = string.Empty;
    }
}
