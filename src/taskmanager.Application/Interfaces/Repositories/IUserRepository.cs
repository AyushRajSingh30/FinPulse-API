using taskmanager.Domain.Entities;
using taskmanager.Domain.Enums;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;

namespace taskmanager.Application.Interfaces.Repositories
{
    /// <summary>
    /// Repository interface for performing database persistence operations on User entities.
    /// </summary>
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
        /// Asynchronously retrieves user and company details using a MongoDB aggregation pipeline based on filter criteria.
        /// </summary>
        Task<UserCompanyDetailsDto?> GetUserCompanyDetailsAsync(LoggingProperties loggingProperties, UserCompanyFilterDto filter, CancellationToken cancellationToken = default);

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
