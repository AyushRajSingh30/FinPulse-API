using taskmanager.Domain.Entities;
using taskmanager.Application.DTOs.Common;

namespace taskmanager.Application.Interfaces.Repositories
{
    /// <summary>
    /// Repository interface for managing user invitations within the data store.
    /// </summary>
    public interface IUserInvitedRepository
    {
        /// <summary>
        /// Creates a new user invitation record in the database.
        /// </summary>
        /// <param name="loggingProperties">Properties for structured logging.</param>
        /// <param name="userInvited">The user invitation entity to persist.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task CreateAsync(LoggingProperties loggingProperties, UserInvited userInvited, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves an invitation record by its unique invitation token.
        /// </summary>
        /// <param name="loggingProperties">Properties for structured logging.</param>
        /// <param name="token">The generated invitation token.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The associated UserInvited entity if found; otherwise, null.</returns>
        Task<UserInvited?> GetByTokenAsync(LoggingProperties loggingProperties, string token, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves an invitation record by the invited user's email address.
        /// </summary>
        /// <param name="loggingProperties">Properties for structured logging.</param>
        /// <param name="email">The email address of the invited user.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The associated UserInvited entity if found; otherwise, null.</returns>
        Task<UserInvited?> GetByEmailAsync(LoggingProperties loggingProperties, string email, CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates an existing user invitation record in the database.
        /// </summary>
        /// <param name="loggingProperties">Properties for structured logging.</param>
        /// <param name="userInvited">The user invitation entity with updated details.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task UpdateAsync(LoggingProperties loggingProperties, UserInvited userInvited, CancellationToken cancellationToken = default);

        /// <summary>
        /// Deletes a user invitation record from the database by its unique identifier.
        /// </summary>
        /// <param name="loggingProperties">Properties for structured logging.</param>
        /// <param name="id">The unique identifier of the invitation record.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task DeleteAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
    }
}
