using enterpriseCore.Api.Common;
using enterpriseCore.Api.Model.Enum;
using System.ComponentModel.DataAnnotations;

namespace EnterpriseCore.Model.RequestDto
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
