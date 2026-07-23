using enterpriseCore.Api.Model.Common;
using System.Threading;
using System.Threading.Tasks;

namespace EnterpriseCore.Services.Interface
{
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
