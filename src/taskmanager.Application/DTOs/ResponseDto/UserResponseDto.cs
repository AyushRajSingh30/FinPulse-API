using taskmanager.Domain.Enums;

namespace taskmanager.Application.DTOs.ResponseDto
{
    public class UserResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public UserRole Role { get; set; }
        public UserStatus Status { get; set; }
        public string? PhoneCode { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Designation { get; set; }
        public string? ProfilePicture { get; set; }
        public AuthProvider AuthProvider { get; set; }
        public string? CompanyName { get; set; }
        public bool TwoFactorEnabled { get; set; } = false;
    }
}
