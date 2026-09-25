using System.Diagnostics;
using System.Net;
using System.Net.Mail;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Entities;
using taskmanager.Domain.Exceptions;

namespace taskmanager.Application.Services
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

    public class EmailConfigurationService : IEmailConfigurationService
    {
        private readonly IEmailConfigurationRepository _emailConfigRepository;
        private readonly IEncryption _encryption;
        private readonly ILogger _logger;

        public EmailConfigurationService(
            IEmailConfigurationRepository emailConfigRepository,
            IEncryption encryption,
            ILoggerProvider logger)
        {
            _emailConfigRepository = emailConfigRepository;
            _encryption = encryption;
            _logger = logger.GetLogger<EmailConfigurationService>();
        }

        public async Task<EmailConfigurationResponseDto?> GetConfigurationAsync(LoggingProperties loggingProperties, string? companyId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetConfigurationAsync), watch.ElapsedMilliseconds);

                var config = await _emailConfigRepository.GetByCompanyIdAsync(loggingProperties, companyId, cancellationToken);
                bool isFallback = false;

                if (config == null && !string.IsNullOrWhiteSpace(companyId))
                {
                    // Fall back to SuperAdmin / Global configuration
                    config = await _emailConfigRepository.GetGlobalOrSuperAdminConfigAsync(loggingProperties, cancellationToken);
                    isFallback = config != null;
                }

                if (config == null)
                {
                    return null;
                }

                return MapToResponseDto(config, isFallback);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetConfigurationAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetConfigurationAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<EmailConfigurationResponseDto> SaveConfigurationAsync(LoggingProperties loggingProperties, EmailConfigurationDto dto, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(SaveConfigurationAsync), watch.ElapsedMilliseconds);

                var targetCompanyId = string.IsNullOrWhiteSpace(dto.CompanyId) ? loggingProperties.CompanyId : dto.CompanyId;
                var existing = await _emailConfigRepository.GetByCompanyIdAsync(loggingProperties, targetCompanyId, cancellationToken);

                string passwordToStore = string.Empty;
                if (!string.IsNullOrWhiteSpace(dto.Password))
                {
                    passwordToStore = _encryption.EncryptString(dto.Password);
                }
                else if (existing != null && !string.IsNullOrWhiteSpace(existing.Password))
                {
                    passwordToStore = existing.Password;
                }
                else
                {
                    throw AppException.BadRequest("Password / App Password is required for SMTP configuration.");
                }

                if (existing != null)
                {
                    existing.DeliveryMethod = string.IsNullOrWhiteSpace(dto.DeliveryMethod) ? "Smtp" : dto.DeliveryMethod;
                    existing.Provider = string.IsNullOrWhiteSpace(dto.Provider) ? "Gmail" : dto.Provider;
                    existing.Host = dto.Host.Trim();
                    existing.Port = dto.Port;
                    existing.EnableSsl = dto.EnableSsl;
                    existing.Username = dto.Username.Trim();
                    existing.Password = passwordToStore;
                    existing.FromEmail = dto.FromEmail.Trim();
                    existing.FromName = dto.FromName?.Trim();
                    existing.IsEnabled = dto.IsEnabled;
                    existing.ModifiedOn = DateTime.UtcNow;
                    existing.ModifiedBy = loggingProperties.UserID;

                    await _emailConfigRepository.UpdateAsync(loggingProperties, existing, cancellationToken);
                    return MapToResponseDto(existing, isFallback: false);
                }
                else
                {
                    var newConfig = new EmailConfiguration
                    {
                        CompanyId = targetCompanyId,
                        DeliveryMethod = string.IsNullOrWhiteSpace(dto.DeliveryMethod) ? "Smtp" : dto.DeliveryMethod,
                        Provider = string.IsNullOrWhiteSpace(dto.Provider) ? "Gmail" : dto.Provider,
                        Host = dto.Host.Trim(),
                        Port = dto.Port,
                        EnableSsl = dto.EnableSsl,
                        Username = dto.Username.Trim(),
                        Password = passwordToStore,
                        FromEmail = dto.FromEmail.Trim(),
                        FromName = dto.FromName?.Trim(),
                        IsEnabled = dto.IsEnabled,
                        CreatedOn = DateTime.UtcNow,
                        CreatedBy = loggingProperties.UserID,
                        ModifiedOn = DateTime.UtcNow,
                        ModifiedBy = loggingProperties.UserID
                    };

                    await _emailConfigRepository.CreateAsync(loggingProperties, newConfig, cancellationToken);
                    return MapToResponseDto(newConfig, isFallback: false);
                }
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(SaveConfigurationAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(SaveConfigurationAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<bool> TestConnectionAsync(LoggingProperties loggingProperties, TestEmailConnectionDto dto, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(TestConnectionAsync), watch.ElapsedMilliseconds);

                var targetCompanyId = string.IsNullOrWhiteSpace(dto.CompanyId) ? loggingProperties.CompanyId : dto.CompanyId;
                var existing = await _emailConfigRepository.GetByCompanyIdAsync(loggingProperties, targetCompanyId, cancellationToken);

                string plainPassword = dto.Password ?? string.Empty;
                if (string.IsNullOrWhiteSpace(plainPassword))
                {
                    if (existing != null && !string.IsNullOrWhiteSpace(existing.Password))
                    {
                        plainPassword = _encryption.DecryptString(existing.Password);
                    }
                    else
                    {
                        throw AppException.BadRequest("Password / App Password is required to test SMTP connection.");
                    }
                }

                var recipient = string.IsNullOrWhiteSpace(dto.RecipientEmail) ? dto.FromEmail : dto.RecipientEmail;

                using var client = new SmtpClient(dto.Host.Trim(), dto.Port)
                {
                    Credentials = new NetworkCredential(dto.Username.Trim(), plainPassword),
                    EnableSsl = dto.EnableSsl,
                    Timeout = 10000
                };

                using var mailMessage = new MailMessage
                {
                    From = new MailAddress(dto.FromEmail.Trim(), dto.FromName ?? "Task Manager"),
                    Subject = "Task Manager - SMTP Test Email",
                    IsBodyHtml = true,
                    Body = $@"
                        <div style=""font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 24px; border: 1px solid #e5e7eb; border-radius: 12px; background: #ffffff;"">
                            <div style=""background: #3b3663; padding: 16px 20px; border-radius: 8px; margin-bottom: 20px;"">
                                <h2 style=""color: #ffffff; margin: 0; font-size: 20px;"">Task Manager</h2>
                            </div>
                            <h3 style=""color: #111827; margin-top: 0;"">SMTP Connection Successful!</h3>
                            <p style=""color: #4b5563; font-size: 14px; line-height: 1.6;"">
                                This email confirms that your outgoing mail server settings have been tested and verified successfully.
                            </p>
                            <table style=""width: 100%; border-collapse: collapse; margin: 16px 0; font-size: 13px; color: #374151;"">
                                <tr>
                                    <td style=""padding: 8px; border-bottom: 1px solid #f3f4f6; font-weight: bold; width: 140px;"">SMTP Host:</td>
                                    <td style=""padding: 8px; border-bottom: 1px solid #f3f4f6;"">{dto.Host}:{dto.Port}</td>
                                </tr>
                                <tr>
                                    <td style=""padding: 8px; border-bottom: 1px solid #f3f4f6; font-weight: bold;"">Username:</td>
                                    <td style=""padding: 8px; border-bottom: 1px solid #f3f4f6;"">{dto.Username}</td>
                                </tr>
                                <tr>
                                    <td style=""padding: 8px; border-bottom: 1px solid #f3f4f6; font-weight: bold;"">From Email:</td>
                                    <td style=""padding: 8px; border-bottom: 1px solid #f3f4f6;"">{dto.FromEmail}</td>
                                </tr>
                                <tr>
                                    <td style=""padding: 8px; border-bottom: 1px solid #f3f4f6; font-weight: bold;"">Verified At:</td>
                                    <td style=""padding: 8px; border-bottom: 1px solid #f3f4f6;"">{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC</td>
                                </tr>
                            </table>
                            <p style=""color: #9ca3af; font-size: 12px; margin-top: 24px;"">
                                Sent automatically by Task Manager Email Service.
                            </p>
                        </div>"
                };

                mailMessage.To.Add(recipient.Trim());

                await client.SendMailAsync(mailMessage, cancellationToken);

                // Update verification status on existing config
                if (existing != null)
                {
                    existing.IsVerified = true;
                    existing.LastTestedAt = DateTime.UtcNow;
                    existing.LastTestError = null;
                    await _emailConfigRepository.UpdateAsync(loggingProperties, existing, cancellationToken);
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(TestConnectionAsync), ex.Message);

                // Record failure on existing config
                var targetCompanyId = string.IsNullOrWhiteSpace(dto.CompanyId) ? loggingProperties.CompanyId : dto.CompanyId;
                var existing = await _emailConfigRepository.GetByCompanyIdAsync(loggingProperties, targetCompanyId, cancellationToken);
                if (existing != null)
                {
                    existing.IsVerified = false;
                    existing.LastTestedAt = DateTime.UtcNow;
                    existing.LastTestError = ex.Message;
                    await _emailConfigRepository.UpdateAsync(loggingProperties, existing, cancellationToken);
                }

                throw AppException.BadRequest($"SMTP connection test failed: {ex.Message}");
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(TestConnectionAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<bool> DeleteConfigurationAsync(LoggingProperties loggingProperties, string? companyId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(DeleteConfigurationAsync), watch.ElapsedMilliseconds);

                var targetCompanyId = string.IsNullOrWhiteSpace(companyId) ? loggingProperties.CompanyId : companyId;
                var existing = await _emailConfigRepository.GetByCompanyIdAsync(loggingProperties, targetCompanyId, cancellationToken);

                if (existing == null)
                {
                    throw AppException.NotFound("Email configuration not found.");
                }

                return await _emailConfigRepository.DeleteAsync(loggingProperties, existing.Id, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(DeleteConfigurationAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(DeleteConfigurationAsync), watch.ElapsedMilliseconds);
            }
        }

        private static EmailConfigurationResponseDto MapToResponseDto(EmailConfiguration config, bool isFallback)
        {
            return new EmailConfigurationResponseDto
            {
                Id = config.Id,
                CompanyId = config.CompanyId,
                IsSuperAdminFallback = isFallback,
                DeliveryMethod = config.DeliveryMethod,
                Provider = config.Provider,
                Host = config.Host,
                Port = config.Port,
                EnableSsl = config.EnableSsl,
                Username = config.Username,
                HasPassword = !string.IsNullOrEmpty(config.Password),
                FromEmail = config.FromEmail,
                FromName = config.FromName,
                IsEnabled = config.IsEnabled,
                IsVerified = config.IsVerified,
                LastTestedAt = config.LastTestedAt,
                LastTestError = config.LastTestError,
                CreatedOn = config.CreatedOn,
                ModifiedOn = config.ModifiedOn
            };
        }
    }
}
