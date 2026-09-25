using System.Diagnostics;
using System.Net;
using Asp.Versioning;
using taskmanager.Api.Authorization.Attributes;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace taskmanager.Api.Controllers
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/v{version:apiVersion}/[controller]")]
    [Authorize]
    public class EmailConfigurationController : BaseController
    {
        private readonly IEmailConfigurationService _emailConfigurationService;
        private readonly ILogger _logger;

        public EmailConfigurationController(ILoggerProvider loggerHelper, IEmailConfigurationService emailConfigurationService)
        {
            _emailConfigurationService = emailConfigurationService;
            _logger = loggerHelper.GetLogger<EmailConfigurationController>();
        }

        /// <summary>
        /// Gets the current email configuration for the company or SuperAdmin fallback.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetConfiguration([FromQuery] string? companyId, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                var targetCompanyId = string.IsNullOrWhiteSpace(companyId) ? loggingProperties.CompanyId : companyId;
                LoggingHelper.LogRequestReceived(loggingProperties, new { targetCompanyId }, _logger, nameof(GetConfiguration), watch);

                var config = await _emailConfigurationService.GetConfigurationAsync(loggingProperties, targetCompanyId, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = "Email configuration retrieved successfully";
                response.Data = config;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetConfiguration), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetConfiguration), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetConfiguration), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Saves or updates the email configuration for the company.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SaveConfiguration([FromBody] EmailConfigurationDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                if (string.IsNullOrWhiteSpace(dto.CompanyId))
                {
                    dto.CompanyId = loggingProperties.CompanyId;
                }

                LoggingHelper.LogRequestReceived(loggingProperties, new { dto.CompanyId, dto.Host, dto.Port, dto.FromEmail }, _logger, nameof(SaveConfiguration), watch);

                var config = await _emailConfigurationService.SaveConfigurationAsync(loggingProperties, dto, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = "Email configuration saved successfully";
                response.Data = config;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(SaveConfiguration), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(SaveConfiguration), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(SaveConfiguration), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Tests SMTP server connection and sends an optional test email.
        /// </summary>
        [HttpPost("test")]
        public async Task<IActionResult> TestConnection([FromBody] TestEmailConnectionDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                if (string.IsNullOrWhiteSpace(dto.CompanyId))
                {
                    dto.CompanyId = loggingProperties.CompanyId;
                }

                LoggingHelper.LogRequestReceived(loggingProperties, new { dto.Host, dto.Port, dto.RecipientEmail }, _logger, nameof(TestConnection), watch);

                var success = await _emailConfigurationService.TestConnectionAsync(loggingProperties, dto, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = "SMTP connection verified successfully! A test email has been dispatched.";
                response.Data = new { verified = success };
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(TestConnection), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(TestConnection), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(TestConnection), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Deletes the custom email configuration for the company to fall back to SuperAdmin defaults.
        /// </summary>
        [HttpDelete]
        public async Task<IActionResult> DeleteConfiguration([FromQuery] string? companyId, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                var targetCompanyId = string.IsNullOrWhiteSpace(companyId) ? loggingProperties.CompanyId : companyId;
                LoggingHelper.LogRequestReceived(loggingProperties, new { targetCompanyId }, _logger, nameof(DeleteConfiguration), watch);

                var deleted = await _emailConfigurationService.DeleteConfigurationAsync(loggingProperties, targetCompanyId, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = "Email configuration deleted. Company will now use system fallback.";
                response.Data = new { deleted };
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(DeleteConfiguration), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(DeleteConfiguration), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(DeleteConfiguration), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }
    }
}
