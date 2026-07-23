using enterpriseCore.Api.Model.Common;
using enterpriseCore.Api.Model.Entity;
using enterpriseCore.Api.Model.RequestDto;
using EnterpriseCore.Model.RequestDto;
using EnterpriseCore.Model.ResponseDto;
using System.Threading;
using System.Threading.Tasks;

namespace EnterpriseCore.Services.Interface
{
    public interface IAuthService
    {
        /// <summary>
        /// Registers a new user.
        /// </summary>
        Task<Users> RegisterAsync(LoggingProperties loggingProperties, UserCreateDto dto, string ipAddress, CancellationToken cancellationToken = default);

        /// <summary>
        /// Verifies a user's email verification OTP.
        /// </summary>
        Task<LoginResponseDto> VerifyEmailAsync(LoggingProperties loggingProperties, VerifyOtpRequestDto request, string ipAddress, CancellationToken cancellationToken = default);

        /// <summary>
        /// Authenticates user credentials, locks account if attempts limit is reached,
        /// and returns login state (potentially triggering OTP generation).
        /// </summary>
        Task<LoginResponseDto> LoginAsync(LoggingProperties loggingProperties, LoginRequestDto request, string ipAddress, CancellationToken cancellationToken = default);

        /// <summary>
        /// Verifies a 2-factor OTP code, resets lock attempts, and issues authorization tokens.
        /// </summary>
        Task<LoginResponseDto> VerifyOtpAsync(LoggingProperties loggingProperties, VerifyOtpRequestDto request, string ipAddress, CancellationToken cancellationToken = default);

        /// <summary>
        /// Resends a 2-factor or verification OTP.
        /// </summary>
        Task ResendOtpAsync(LoggingProperties loggingProperties, ResendOtpRequestDto request, string ipAddress, CancellationToken cancellationToken = default);

        /// <summary>
        /// Validates social ID token, registers user if they do not exist, and returns login response.
        /// </summary>
        Task<LoginResponseDto> SocialLoginAsync(LoggingProperties loggingProperties, SocialLoginRequestDto dto, string ipAddress, CancellationToken cancellationToken = default);

        /// <summary>
        /// Resets the user password after verifying the OTP code.
        /// </summary>
        Task ResetPasswordAsync(LoggingProperties loggingProperties, ResetPasswordRequestDto request, CancellationToken cancellationToken = default);

        /// <summary>
        /// Revokes (deletes) the refresh token and clears the session state.
        /// </summary>
        Task LogoutAsync(LoggingProperties loggingProperties, string refreshToken, CancellationToken cancellationToken = default);
    }
}
