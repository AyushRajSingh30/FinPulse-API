using leadtracker.Domain.Entities;
using leadtracker.Application.DTOs.Common;

namespace leadtracker.Application.Interfaces.Repositories
{
    public interface IRefreshTokenRepository
    {
        /// <summary>
        /// Asynchronously inserts a new refresh token.
        /// </summary>
        Task CreateAsync(LoggingProperties loggingProperties, RefreshToken token, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a refresh token by its token string.
        /// </summary>
        Task<RefreshToken?> GetByTokenAsync(LoggingProperties loggingProperties, string token, CancellationToken cancellationToken = default);

        /// <summary>
        /// Deletes a refresh token by its token string.
        /// </summary>
        Task DeleteByTokenAsync(LoggingProperties loggingProperties, string token, CancellationToken cancellationToken = default);
    }
}
