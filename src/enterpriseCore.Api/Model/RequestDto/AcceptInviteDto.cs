using enterpriseCore.Api.Common;
using System.ComponentModel.DataAnnotations;

namespace EnterpriseCore.Model.RequestDto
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
