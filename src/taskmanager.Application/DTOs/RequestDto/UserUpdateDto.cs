using taskmanager.Domain.Common;
using taskmanager.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace taskmanager.Application.DTOs.RequestDto
{
    public class UserUpdateDto
    {
        public string? FName { get; set; }

        public string? LName { get; set; }

        [EmailAddress(ErrorMessage = AppMessage.InvalidEmailFormat)]
        public string? Email { get; set; }

        public UserRole? Role { get; set; }

        public UserStatus? Status { get; set; }

        public string? PhoneCode { get; set; }
        public string? PhoneNumber { get; set; }

        public string? Designation { get; set; }
        public string? ProfilePicture { get; set; }
        public bool? TwoFactorEnabled { get; set; }
    }
}
