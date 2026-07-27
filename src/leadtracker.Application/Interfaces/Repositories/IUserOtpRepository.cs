using leadtracker.Domain.Entities;
using leadtracker.Application.DTOs.Common;

namespace leadtracker.Application.Interfaces.Repositories
{
    public interface IUserOtpRepository
    {
        /// <summary>
        /// Inserts a new OTP record.
        /// </summary>
        Task CreateAsync(LoggingProperties loggingProperties, UserOtp userOtp, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the latest active, unused, unexpired OTP for a user ID.
        /// </summary>
        Task<UserOtp?> GetActiveOtpByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Replaces/updates an existing OTP record.
        /// </summary>
        Task UpdateAsync(LoggingProperties loggingProperties, UserOtp userOtp, CancellationToken cancellationToken = default);

        /// <summary>
        /// Deletes all OTP records linked to a user ID.
        /// </summary>
        Task DeleteByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Deletes a specific OTP record by its identifier.
        /// </summary>
        Task DeleteAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
    }
}
