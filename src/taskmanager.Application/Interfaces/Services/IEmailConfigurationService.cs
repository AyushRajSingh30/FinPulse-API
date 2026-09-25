using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;

namespace taskmanager.Application.Interfaces.Services
{
    public interface IEmailConfigurationService
    {
        Task<EmailConfigurationResponseDto?> GetConfigurationAsync(LoggingProperties loggingProperties, string? companyId, CancellationToken cancellationToken = default);
        Task<EmailConfigurationResponseDto> SaveConfigurationAsync(LoggingProperties loggingProperties, EmailConfigurationDto dto, CancellationToken cancellationToken = default);
        Task<bool> TestConnectionAsync(LoggingProperties loggingProperties, TestEmailConnectionDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteConfigurationAsync(LoggingProperties loggingProperties, string? companyId, CancellationToken cancellationToken = default);
    }
}
