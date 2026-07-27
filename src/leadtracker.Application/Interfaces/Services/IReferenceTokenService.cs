using leadtracker.Application.DTOs.Common;
using leadtracker.Application.DTOs.ResponseDto;

namespace leadtracker.Application.Interfaces.Services
{
    public interface IReferenceTokenService
    {
        /// <summary>
        /// Validates a refresh token, revokes it, and generates a new access token and rotated refresh token.
        /// </summary>
        Task<LoginResponseDto> RefreshSessionAsync(LoggingProperties loggingProperties, string token, string ipAddress, CancellationToken cancellationToken = default);

        /// <summary>
        /// Revokes (deletes) a refresh token from the database.
        /// </summary>
        Task RevokeSessionAsync(LoggingProperties loggingProperties, string token, CancellationToken cancellationToken = default);
    }
}
