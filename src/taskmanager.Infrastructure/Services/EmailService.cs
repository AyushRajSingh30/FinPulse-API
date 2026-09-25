using System.Diagnostics;
using System.Net;
using System.Net.Mail;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;

namespace taskmanager.Infrastructure.Services
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

    public class EmailService : IEmailService
    {
        private readonly ILogger _logger;
        private readonly IEmailConfigurationRepository? _emailConfigRepository;
        private readonly IEncryption? _encryption;

        public EmailService(
            ILoggerProvider logger,
            IEmailConfigurationRepository? emailConfigRepository = null,
            IEncryption? encryption = null)
        {
            _logger = logger.GetLogger<EmailService>();
            _emailConfigRepository = emailConfigRepository;
            _encryption = encryption;
        }

        /// <summary>
        /// Sends an OTP email using effective company or SuperAdmin SMTP configuration.
        /// </summary>
        public async Task SendOtpEmailAsync(LoggingProperties loggingProperties, string email, string otpCode, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(SendOtpEmailAsync), watch.ElapsedMilliseconds);

                if (_emailConfigRepository != null && _encryption != null)
                {
                    await DispatchSmtpEmailAsync(
                        loggingProperties,
                        email,
                        "Your Verification Code - Task Manager",
                        $@"
                        <div style=""font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 24px; border: 1px solid #e5e7eb; border-radius: 12px; background: #ffffff;"">
                            <div style=""background: #3b3663; padding: 16px 20px; border-radius: 8px; margin-bottom: 20px;"">
                                <h2 style=""color: #ffffff; margin: 0; font-size: 20px;"">Task Manager</h2>
                            </div>
                            <h3 style=""color: #111827; margin-top: 0;"">Verification Code</h3>
                            <p style=""color: #4b5563; font-size: 14px; line-height: 1.6;"">
                                Use the following OTP to verify your account or complete your sign-in:
                            </p>
                            <div style=""margin: 24px 0; text-align: center;"">
                                <span style=""display: inline-block; font-size: 32px; font-weight: bold; letter-spacing: 6px; color: #3b3663; background: #f3f4f6; padding: 12px 24px; border-radius: 8px; border: 1px dashed #9ca3af;"">
                                    {otpCode}
                                </span>
                            </div>
                            <p style=""color: #6b7280; font-size: 13px;"">
                                This OTP is valid for 10 minutes. If you did not request this code, please ignore this email.
                            </p>
                        </div>",
                        cancellationToken);
                }

                _logger.Enrich(loggingProperties)
                    .Information("OTP '{OtpCode}' processed for email '{Email}'.", otpCode, email);
            }
            catch (Exception ex)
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
        /// Sends an invite email using effective company or SuperAdmin SMTP configuration.
        /// </summary>
        public async Task SendInviteEmailAsync(LoggingProperties loggingProperties, string email, string inviteLink, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(SendInviteEmailAsync), watch.ElapsedMilliseconds);

                if (_emailConfigRepository != null && _encryption != null)
                {
                    await DispatchSmtpEmailAsync(
                        loggingProperties,
                        email,
                        "You've Been Invited to Task Manager",
                        $@"
                        <div style=""font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 24px; border: 1px solid #e5e7eb; border-radius: 12px; background: #ffffff;"">
                            <div style=""background: #3b3663; padding: 16px 20px; border-radius: 8px; margin-bottom: 20px;"">
                                <h2 style=""color: #ffffff; margin: 0; font-size: 20px;"">Task Manager</h2>
                            </div>
                            <h3 style=""color: #111827; margin-top: 0;"">Welcome to the Team!</h3>
                            <p style=""color: #4b5563; font-size: 14px; line-height: 1.6;"">
                                You have been invited to join Task Manager. Click the button below to accept your invitation and activate your account:
                            </p>
                            <div style=""margin: 24px 0;"">
                                <a href=""{inviteLink}"" style=""display: inline-block; background: #3b3663; color: #ffffff; text-decoration: none; padding: 12px 24px; border-radius: 8px; font-weight: bold; font-size: 14px;"">
                                    Accept Invitation
                                </a>
                            </div>
                            <p style=""color: #6b7280; font-size: 13px;"">
                                Or copy and paste this link into your browser:<br/>
                                <a href=""{inviteLink}"" style=""color: #4f46e5; word-break: break-all;"">{inviteLink}</a>
                            </p>
                        </div>",
                        cancellationToken);
                }

                _logger.Enrich(loggingProperties)
                    .Information("Invite link '{InviteLink}' processed for email '{Email}'.", inviteLink, email);
            }
            catch (Exception ex)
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

        private async Task DispatchSmtpEmailAsync(LoggingProperties loggingProperties, string recipientEmail, string subject, string htmlBody, CancellationToken cancellationToken)
        {
            if (_emailConfigRepository == null || _encryption == null) return;

            var config = await _emailConfigRepository.GetEffectiveConfigAsync(loggingProperties, loggingProperties.CompanyId, cancellationToken);
            if (config == null || !config.IsEnabled || string.IsNullOrWhiteSpace(config.Host) || string.IsNullOrWhiteSpace(config.Username))
            {
                _logger.Enrich(loggingProperties).Information("No active custom or SuperAdmin SMTP config found for company '{CompanyId}'. Email dispatch skipped.", loggingProperties.CompanyId);
                return;
            }

            string plainPassword;
            try
            {
                plainPassword = _encryption.DecryptString(config.Password);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Warning("Failed to decrypt SMTP password for company '{CompanyId}': {Message}", config.CompanyId, ex.Message);
                return;
            }

            using var client = new SmtpClient(config.Host.Trim(), config.Port)
            {
                Credentials = new NetworkCredential(config.Username.Trim(), plainPassword),
                EnableSsl = config.EnableSsl,
                Timeout = 10000
            };

            using var mail = new MailMessage
            {
                From = new MailAddress(config.FromEmail.Trim(), config.FromName ?? "Task Manager"),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            mail.To.Add(recipientEmail.Trim());

            await client.SendMailAsync(mail, cancellationToken);
            _logger.Enrich(loggingProperties).Information("SMTP Email dispatched to '{Email}' using host '{Host}' (Company: '{CompanyId}').", recipientEmail, config.Host, config.CompanyId ?? "SuperAdmin-Fallback");
        }
    }
}
