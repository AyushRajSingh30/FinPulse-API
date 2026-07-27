using leadtracker.Domain.Common;
using leadtracker.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace leadtracker.Application.DTOs.RequestDto
{
    public class InviteUserDto
    {
        [Required(ErrorMessage = AppMessage.EmailRequired)]
        [EmailAddress(ErrorMessage = AppMessage.InvalidEmailFormat)]
        public string Email { get; set; }

        [Required(ErrorMessage = AppMessage.FirstNameRequired)]
        public string FName { get; set; }

        [Required(ErrorMessage = AppMessage.LastNameRequired)]
        public string LName { get; set; }

        [Required(ErrorMessage = AppMessage.RoleRequired)]
        public UserRole Role { get; set; }
    }
}
