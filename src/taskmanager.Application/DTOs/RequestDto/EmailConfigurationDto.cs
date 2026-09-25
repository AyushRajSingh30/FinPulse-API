using System.ComponentModel.DataAnnotations;
using taskmanager.Domain.Enums;

namespace taskmanager.Application.DTOs.RequestDto
{
    public class EmailConfigurationDto
    {
        public string? CompanyId { get; set; }

        public DeliveryMethod DeliveryMethod { get; set; } = DeliveryMethod.Smtp;

        public EmailProvider Provider { get; set; } = EmailProvider.Gmail;

        [Required(ErrorMessage = "SMTP host is required")]
        public string Host { get; set; } = string.Empty;

        [Range(1, 65535, ErrorMessage = "Port must be between 1 and 65535")]
        public int Port { get; set; } = 587;

        public bool EnableSsl { get; set; } = true;

        [Required(ErrorMessage = "Username is required")]
        public string Username { get; set; } = string.Empty;

        public string? Password { get; set; }

        [Required(ErrorMessage = "From Email is required")]
        [EmailAddress(ErrorMessage = "Invalid From Email address")]
        public string FromEmail { get; set; } = string.Empty;

        public string? FromName { get; set; }

        public bool IsEnabled { get; set; } = true;
    }
}
