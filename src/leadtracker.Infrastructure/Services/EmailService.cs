using leadtracker.Application.DTOs.Common;
using leadtracker.Application.Interfaces.Services;
using leadtracker.Application.Logging;
using System.Diagnostics;

namespace leadtracker.Infrastructure.Services
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = leadtracker.Application.Interfaces.Services.ILoggerProvider;

    public class EmailService : IEmailService
    {
        private readonly ILogger _logger;

        public EmailService(ILoggerProvider logger)
        {
            _logger = logger.GetLogger<EmailService>();
        }

        /// <summary>
        /// Simulates sending an OTP to a recipient's email address by logging the transaction.
        /// </summary>
        public async Task SendOtpEmailAsync(LoggingProperties loggingProperties, string email, string otpCode, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(SendOtpEmailAsync), watch.ElapsedMilliseconds);

                // Dummy dispatch logic as per specs
                _logger.Enrich(loggingProperties)
                    .Information("Dummy Email Dispatch: OTP '{OtpCode}' sent to email address '{Email}'.", otpCode, email);

                await Task.CompletedTask;
            }
            catch (System.Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(SendOtpEmailAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(SendOtpEmailAsync), watch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Simulates sending an invite link to a recipient's email address by logging the transaction.
        /// </summary>
        public async Task SendInviteEmailAsync(LoggingProperties loggingProperties, string email, string inviteLink, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(SendInviteEmailAsync), watch.ElapsedMilliseconds);

                // Dummy dispatch logic
                _logger.Enrich(loggingProperties)
                    .Information("Dummy Email Dispatch: Invite link '{InviteLink}' sent to email address '{Email}'.", inviteLink, email);

                await Task.CompletedTask;
            }
            catch (System.Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(SendInviteEmailAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(SendInviteEmailAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
