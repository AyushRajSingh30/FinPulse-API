using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.DTOs.ResponseDto;

namespace FinPulse.Application.Interfaces.Services
{
    public interface IEmailConfigurationService
    {
        Task<EmailConfigurationResponseDto?> GetConfigurationAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default);
        Task<EmailConfigurationResponseDto> SaveConfigurationAsync(LoggingProperties loggingProperties, EmailConfigurationDto dto, CancellationToken cancellationToken = default);
        Task<bool> TestConnectionAsync(LoggingProperties loggingProperties, TestEmailConnectionDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteConfigurationAsync(LoggingProperties loggingProperties, string? companyId, CancellationToken cancellationToken = default);
    }
}
