using leadtracker.Domain.Entities;
using leadtracker.Domain.Enums;
using leadtracker.Application.DTOs.Common;
using leadtracker.Application.DTOs.RequestDto;
using leadtracker.Application.DTOs.ResponseDto;

namespace leadtracker.Application.Interfaces.Repositories
{
    public interface IUserRepository
    {
        /// <summary>
        /// Asynchronously creates a new user.
        /// </summary>
        Task CreateAsync(LoggingProperties loggingProperties, Users user, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously finds a user by their ID.
        /// </summary>
        Task<Users?> GetByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves detailed user information by ID with company and owner lookups.
        /// </summary>
        Task<UserDetailDto?> GetUserDetailedByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously finds a user by their email address.
        /// </summary>
        Task<Users?> GetByEmailAsync(LoggingProperties loggingProperties, string email, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously finds the primary admin user for a company.
        /// </summary>
        Task<Users?> GetPrimaryUserByCompanyIdAsync(LoggingProperties loggingProperties, string companyId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves all users associated with a company.
        /// </summary>
        Task<List<Users>> GetUsersByCompanyIdAsync(LoggingProperties loggingProperties, string companyId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves all users matching the filter criteria along with total count.
        /// </summary>
        Task<(List<UserListDto> Items, long TotalCount)> GetUsersAsync(LoggingProperties loggingProperties, UserFilterDto filter, CancellationToken cancellationToken = default);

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
