using enterpriseCore.Api.Model.Common;
using enterpriseCore.Api.Model.Entity;
using System.Threading;
using System.Threading.Tasks;

namespace enterpriseCore.Api.Repository.Interfaces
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
