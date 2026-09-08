using taskmanager.Application.DTOs.Common;

namespace taskmanager.Application.Interfaces.Services
{
    /// <summary>
    /// Service interface for dispatching notification, OTP verification, and invitation emails.
    /// </summary>
    public interface IEmailService
    {
        /// <summary>
        /// Asynchronously sends an OTP email.
        /// </summary>
        /// <param name="loggingProperties">Common logging properties.</param>
        /// <param name="email">The recipient's email address.</param>
        /// <param name="otpCode">The 6-digit OTP code.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        Task SendOtpEmailAsync(LoggingProperties loggingProperties, string email, string otpCode, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously sends an invite email.
        /// </summary>
        Task SendInviteEmailAsync(LoggingProperties loggingProperties, string email, string inviteLink, CancellationToken cancellationToken = default);
    }
}
