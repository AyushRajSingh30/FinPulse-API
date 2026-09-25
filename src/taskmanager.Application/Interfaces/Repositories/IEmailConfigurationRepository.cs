using taskmanager.Application.DTOs.Common;
using taskmanager.Domain.Entities;

namespace taskmanager.Application.Interfaces.Repositories
{
    public interface IEmailConfigurationRepository
    {
        Task<EmailConfiguration?> GetByCompanyIdAsync(LoggingProperties loggingProperties, string? companyId, CancellationToken cancellationToken = default);
        Task<EmailConfiguration?> GetGlobalOrSuperAdminConfigAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default);
        Task<EmailConfiguration?> GetEffectiveConfigAsync(LoggingProperties loggingProperties, string? companyId, CancellationToken cancellationToken = default);
        Task<EmailConfiguration?> GetByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
        Task CreateAsync(LoggingProperties loggingProperties, EmailConfiguration configuration, CancellationToken cancellationToken = default);
        Task UpdateAsync(LoggingProperties loggingProperties, EmailConfiguration configuration, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
    }
}
