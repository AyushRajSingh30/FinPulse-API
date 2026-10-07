using taskmanager.Domain.Entities;
using taskmanager.Application.DTOs.Common;

namespace taskmanager.Application.Interfaces.Repositories
{
    public interface IMcpAccessTokenRepository
    {
        Task CreateAsync(LoggingProperties loggingProperties, McpAccessToken token, CancellationToken cancellationToken = default);
        Task<McpAccessToken?> GetByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
        Task<McpAccessToken?> GetByTokenHashAsync(LoggingProperties loggingProperties, string tokenHash, CancellationToken cancellationToken = default);
        Task<List<McpAccessToken>> GetByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);
        Task<bool> RevokeAsync(LoggingProperties loggingProperties, string id, string userId, CancellationToken cancellationToken = default);
        Task UpdateLastUsedAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
    }
}
