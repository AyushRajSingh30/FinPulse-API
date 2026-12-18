using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.ResponseDto;

namespace FinPulse.Application.Interfaces.Services
{
    /// <summary>
    /// Service interface for handling refresh token rotation, validation, and user session revocation.
    /// </summary>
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
