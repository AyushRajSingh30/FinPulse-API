using enterpriseCore.Api.Common;
using System.ComponentModel.DataAnnotations;

namespace EnterpriseCore.Model.RequestDto
{
    public class ResendOtpRequestDto
    {
        [Required(ErrorMessage = AppMessage.EmailRequired)]
        [EmailAddress(ErrorMessage = AppMessage.InvalidEmailFormat)]
        public string Email { get; set; } = string.Empty;
    }
}
