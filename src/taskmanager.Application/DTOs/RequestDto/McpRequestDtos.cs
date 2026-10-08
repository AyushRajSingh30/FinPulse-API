using System.ComponentModel.DataAnnotations;

namespace taskmanager.Application.DTOs.RequestDto
{
    public class CreateMcpTokenRequestDto
    {
        [Required(ErrorMessage = "Token name is required")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Token name must be between 2 and 100 characters")]
        public string Name { get; set; } = string.Empty;

        [Range(1, 365, ErrorMessage = "Expiration must be between 1 and 365 days")]
        public int ExpiryDays { get; set; } = 30;

        public List<string> Scopes { get; set; } = new List<string> { "all" };
    }

    public class ValidateMcpTokenRequestDto
    {
        [Required(ErrorMessage = "Token is required")]
        public string Token { get; set; } = string.Empty;
    }
}
