using taskmanager.Domain.Entities;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;

namespace taskmanager.Application.Interfaces.Services
{
    /// <summary>
    /// Service interface for user account management, invitations, profile updates, and email verification.
    /// </summary>
    public interface IUserService
    {
        /// <summary>
        /// Asynchronously creates a new user, saving it to the database.
        /// </summary>
        Task<Users> CreateUserAsync(LoggingProperties loggingProperties, Users user, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously invites a user, generating an invite token and sending an email.
        /// </summary>
        Task InviteUserAsync(LoggingProperties loggingProperties, InviteUserDto dto, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves a user by their unique identifier.
        /// </summary>
        Task<Users?> GetUserByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves detailed user information by unique identifier.
        /// </summary>
        Task<UserDetailDto?> GetUserDetailedByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves a user by their email address.
        /// </summary>
        Task<Users?> GetByEmailAsync(LoggingProperties loggingProperties, string email, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves all users matching the filter criteria.
        /// </summary>
        Task<ListResponseDto> GetUsersAsync(LoggingProperties loggingProperties, UserFilterDto filter, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously updates an existing user's information, checking for email conflicts if updated, and returns the updated detailed user DTO.
        /// </summary>
        Task<UserDetailDto?> UpdateUserAsync(LoggingProperties loggingProperties, string id, UserUpdateDto dto, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously accepts an invite and sets up the user password.
        /// </summary>
        Task AcceptInviteAsync(LoggingProperties loggingProperties, AcceptInviteDto dto, string ipAddress, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously verifies a user's email address using an OTP.
        /// </summary>
        Task VerifyEmailAsync(LoggingProperties loggingProperties, VerifyOtpRequestDto request, string ipAddress, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously deletes a user by their unique identifier.
        /// </summary>
        Task<bool> DeleteUserAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves company details and user details using a MongoDB aggregation pipeline based on UserCompanyFilterDto.
        /// </summary>
        Task<UserCompanyDetailsDto?> GetUserCompanyDetailsAsync(LoggingProperties loggingProperties, UserCompanyFilterDto filter, CancellationToken cancellationToken = default);
    }
}
