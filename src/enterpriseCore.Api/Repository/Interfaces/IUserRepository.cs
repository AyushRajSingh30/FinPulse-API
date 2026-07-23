using enterpriseCore.Api.Model.Common;
using enterpriseCore.Api.Model.Entity;

namespace enterpriseCore.Api.Repository.Interfaces
{
    public interface IUserRepository
    {
        /// <summary>
        /// Asynchronously finds a user by their ID.
        /// </summary>
        Task<Users?> GetByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously finds a user by their email address.
        /// </summary>
        Task<Users?> GetByEmailAsync(LoggingProperties loggingProperties, string email, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously creates a new user.
        /// </summary>
        Task CreateAsync(LoggingProperties loggingProperties, Users user, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously updates an existing user.
        /// </summary>
        Task UpdateAsync(LoggingProperties loggingProperties, Users user, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously deletes a user by their ID.
        /// </summary>
        Task<bool> DeleteAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);
    }
}
