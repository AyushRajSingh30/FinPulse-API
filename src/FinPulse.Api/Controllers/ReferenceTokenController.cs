using Asp.Versioning;
using FinPulse.Api.Authorization.Attributes;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Application.Logging;
using FinPulse.Domain.Common;
using FinPulse.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Net;

namespace FinPulse.Api.Controllers
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = FinPulse.Application.Interfaces.Services.ILoggerProvider;

    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class ReferenceTokenController : BaseController
    {
        private readonly IReferenceTokenService _referenceTokenService;
        private readonly Microsoft.Extensions.Configuration.IConfiguration _configuration;
        private readonly ILogger _logger;
        private readonly Microsoft.Extensions.Hosting.IHostEnvironment _environment;

        public ReferenceTokenController(
            ILoggerProvider loggerHelper,
            IReferenceTokenService referenceTokenService,
            Microsoft.Extensions.Configuration.IConfiguration configuration,
            Microsoft.Extensions.Hosting.IHostEnvironment environment)
        {
            _referenceTokenService = referenceTokenService;
            _configuration = configuration;
            _logger = loggerHelper.GetLogger<ReferenceTokenController>();
            _environment = environment;
        }

        private void SetRefreshTokenCookie(string refreshToken)
        {
            var ttlDays = double.Parse(_configuration[Constants.Jwt.RefreshTokenTtl] ?? "2");
            var isDev = _environment.IsDevelopment();
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = !isDev,
                SameSite = isDev ? SameSiteMode.Lax : SameSiteMode.None,
                Path = "/",
                Expires = System.DateTime.UtcNow.AddDays(ttlDays)
            };
            Response.Cookies.Append("refreshToken", refreshToken, cookieOptions);
        }

        /// <summary>
        /// Reads HttpOnly refresh token cookie, rotates it, and returns a new Access JWT.
        /// </summary>
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, null, _logger, nameof(Refresh), watch);

                var refreshToken = Request.Cookies["refreshToken"]
                    ?? Request.Headers["X-Refresh-Token"].FirstOrDefault();
                if (string.IsNullOrEmpty(refreshToken))
                {
                    throw AppException.Unauthorized(AppMessage.SessionTokenMissing);
                }

                var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                var tokenResponse = await _referenceTokenService.RefreshSessionAsync(loggingProperties, refreshToken, ipAddress, cancellationToken);

                // Set rotated token in response cookie
                SetRefreshTokenCookie(tokenResponse.RefreshToken!);

                var isMobileClient = Request.Headers["X-Client-Type"].ToString().Equals("mobile", StringComparison.OrdinalIgnoreCase);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.LoginSuccess;
                response.Data = new
                {
                    token = tokenResponse.Token,
                    refreshToken = isMobileClient ? tokenResponse.RefreshToken : null,
                    validTo = tokenResponse.ValidTo,
                    permissions = tokenResponse.Permissions,
                    user = tokenResponse.User
                };
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(Refresh), _logger);
            }
            catch (System.Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(Refresh), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(Refresh), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Revokes the active refresh token from the database and clears the HttpOnly cookie from the client.
        /// </summary>
        [Authorize]
        [HttpPost("revoke")]
        public async Task<IActionResult> Revoke(CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, null, _logger, nameof(Revoke), watch);

                var refreshToken = Request.Cookies["refreshToken"]
                    ?? Request.Headers["X-Refresh-Token"].FirstOrDefault();
                if (string.IsNullOrEmpty(refreshToken))
                {
                    throw AppException.Unauthorized(AppMessage.SessionTokenMissing);
                }

                await _referenceTokenService.RevokeSessionAsync(loggingProperties, refreshToken, cancellationToken);

                // Delete the refresh token cookie from the browser client
                Response.Cookies.Delete("refreshToken");

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.SessionRevokedSuccess;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(Revoke), _logger);
            }
            catch (System.Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(Revoke), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(Revoke), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError });
        }

    }
}
