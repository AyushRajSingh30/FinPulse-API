using taskmanager.Domain.Enums;

namespace taskmanager.Application.DTOs.ResponseDto
{
    public class EmailConfigurationResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string? CompanyId { get; set; }
        public bool IsSuperAdminFallback { get; set; }
        public DeliveryMethod DeliveryMethod { get; set; } = DeliveryMethod.Smtp;
        public EmailProvider Provider { get; set; } = EmailProvider.Gmail;
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public bool EnableSsl { get; set; } = true;
        public string Username { get; set; } = string.Empty;
        public bool HasPassword { get; set; }
        public string FromEmail { get; set; } = string.Empty;
        public string? FromName { get; set; }
        public bool IsEnabled { get; set; } = true;
        public bool IsVerified { get; set; } = false;
        public DateTime? LastTestedAt { get; set; }
        public string? LastTestError { get; set; }
        public DateTime CreatedOn { get; set; }
        public DateTime ModifiedOn { get; set; }
    }
}
