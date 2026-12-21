using Asp.Versioning;
using FinPulse.Api.Authorization.Attributes;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Application.Logging;
using FinPulse.Domain.Common;
using FinPulse.Domain.Enums;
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
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth-policy")]
    public class AuthController : BaseController
    {
        private readonly IAuthService _authService;
        private readonly Microsoft.Extensions.Configuration.IConfiguration _configuration;
        private readonly ILogger _logger;
        private readonly Microsoft.Extensions.Hosting.IHostEnvironment _environment;

        public AuthController(
            ILoggerProvider loggerHelper,
            IAuthService authService,
            Microsoft.Extensions.Configuration.IConfiguration configuration,
            Microsoft.Extensions.Hosting.IHostEnvironment environment)
        {
            _authService = authService;
            _configuration = configuration;
            _logger = loggerHelper.GetLogger<AuthController>();
            _environment = environment;
        }


        /// <summary>
        /// Registers a new user. Bypasses authorization.
        /// </summary>
        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] UserCreateDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { Email = dto.Email }, _logger, nameof(Register), watch);

                var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                var user = await _authService.RegisterAsync(loggingProperties, dto, ipAddress, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.Created;
                response.Message = AppMessage.RegistrationSuccessOtpSent;
                response.Data = user;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(Register), _logger);
            }
            catch (System.Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(Register), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(Register), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Asynchronously verifies a user's email verification OTP.
        /// </summary>
        [AllowAnonymous]
        [HttpPost("verify-email")]
        public async Task<IActionResult> VerifyEmail([FromBody] VerifyOtpRequestDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { Email = dto.Email }, _logger, nameof(VerifyEmail), watch);

                var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                var loginResponse = await _authService.VerifyEmailAsync(loggingProperties, dto, ipAddress, cancellationToken);

                if (!string.IsNullOrEmpty(loginResponse.RefreshToken))
                {
                    SetRefreshTokenCookie(loginResponse.RefreshToken);
                }

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.EmailVerifiedSuccess;
                response.Data = new
                {
                    token = loginResponse.Token,
                    validTo = loginResponse.ValidTo,
                    isTwoFactorRequired = loginResponse.IsTwoFactorRequired,
                    permissions = loginResponse.Permissions,
                    user = loginResponse.User
                };
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(VerifyEmail), _logger);
            }
            catch (System.Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(VerifyEmail), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(VerifyEmail), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Authenticates user credentials. If 2FA is enabled, triggers OTP and returns a 2FA prompt response.
        /// </summary>
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { Email = dto.Email }, _logger, nameof(Login), watch);

                var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                var loginResponse = await _authService.LoginAsync(loggingProperties, dto, ipAddress, cancellationToken);

                if (!loginResponse.IsTwoFactorRequired && !string.IsNullOrEmpty(loginResponse.RefreshToken))
                {
                    SetRefreshTokenCookie(loginResponse.RefreshToken);
                }

                var isMobileClient = Request.Headers["X-Client-Type"].ToString().Equals("mobile", StringComparison.OrdinalIgnoreCase);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = loginResponse.IsTwoFactorRequired ? AppMessage.OtpSentSuccess : AppMessage.LoginSuccess;
                response.Data = new
                {
                    token = loginResponse.Token,
                    refreshToken = isMobileClient ? loginResponse.RefreshToken : null,
                    validTo = loginResponse.ValidTo,
                    isTwoFactorRequired = loginResponse.IsTwoFactorRequired,
                    permissions = loginResponse.Permissions,
                    user = loginResponse.User
                };
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(Login), _logger);
            }
            catch (System.Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(Login), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(Login), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Verifies a 2FA OTP code and returns authentication tokens.
        /// </summary>
        [HttpPost("verify-otp")]
        public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequestDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { Email = dto.Email }, _logger, nameof(VerifyOtp), watch);

                var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                var loginResponse = await _authService.VerifyOtpAsync(loggingProperties, dto, ipAddress, cancellationToken);

                if (!string.IsNullOrEmpty(loginResponse.RefreshToken))
                {
                    SetRefreshTokenCookie(loginResponse.RefreshToken);
                }

                var isMobileClient = Request.Headers["X-Client-Type"].ToString().Equals("mobile", StringComparison.OrdinalIgnoreCase);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.LoginSuccess;
                response.Data = new
                {
                    token = loginResponse.Token,
                    refreshToken = isMobileClient ? loginResponse.RefreshToken : null,
                    validTo = loginResponse.ValidTo,
                    isTwoFactorRequired = loginResponse.IsTwoFactorRequired,
                    permissions = loginResponse.Permissions,
                    user = loginResponse.User
                };
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(VerifyOtp), _logger);
            }
            catch (System.Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(VerifyOtp), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(VerifyOtp), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Resends an active OTP code for the user.
        /// </summary>
        [AllowAnonymous]
        [HttpPost("resend-otp")]
        public async Task<IActionResult> ResendOtp([FromBody] ResendOtpRequestDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { Email = dto.Email }, _logger, nameof(ResendOtp), watch);

                var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                await _authService.ResendOtpAsync(loggingProperties, dto, ipAddress, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.OtpSentSuccess;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(ResendOtp), _logger);
            }
            catch (System.Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(ResendOtp), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(ResendOtp), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Authenticates user with Google ID token, registers if they do not exist, and returns login response.
        /// </summary>
        [AllowAnonymous]
        [HttpPost("google/login")]
        public async Task<IActionResult> GoogleLogin([FromBody] SocialLoginRequestDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { Provider = AuthProvider.Google.ToString() }, _logger, nameof(GoogleLogin), watch);

                var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                dto.Provider = AuthProvider.Google;
                var loginResponse = await _authService.SocialLoginAsync(loggingProperties, dto, ipAddress, cancellationToken);

                if (!string.IsNullOrEmpty(loginResponse.RefreshToken))
                {
                    SetRefreshTokenCookie(loginResponse.RefreshToken);
                }

                var isMobileClient = Request.Headers["X-Client-Type"].ToString().Equals("mobile", StringComparison.OrdinalIgnoreCase);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.LoginSuccess;
                response.Data = new
                {
                    token = loginResponse.Token,
                    refreshToken = isMobileClient ? loginResponse.RefreshToken : null,
                    validTo = loginResponse.ValidTo,
                    isTwoFactorRequired = loginResponse.IsTwoFactorRequired,
                    permissions = loginResponse.Permissions,
                    user = loginResponse.User
                };
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GoogleLogin), _logger);
            }
            catch (System.Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GoogleLogin), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GoogleLogin), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Authenticates user with Microsoft ID token, registers if they do not exist, and returns login response.
        /// </summary>
        [AllowAnonymous]
        [HttpPost("microsoft/login")]
        public async Task<IActionResult> MicrosoftLogin([FromBody] SocialLoginRequestDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { Provider = AuthProvider.Microsoft.ToString() }, _logger, nameof(MicrosoftLogin), watch);

                var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
                dto.Provider = AuthProvider.Microsoft;
                var loginResponse = await _authService.SocialLoginAsync(loggingProperties, dto, ipAddress, cancellationToken);

                if (!string.IsNullOrEmpty(loginResponse.RefreshToken))
                {
                    SetRefreshTokenCookie(loginResponse.RefreshToken);
                }

                var isMobileClient = Request.Headers["X-Client-Type"].ToString().Equals("mobile", StringComparison.OrdinalIgnoreCase);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.LoginSuccess;
                response.Data = new
                {
                    token = loginResponse.Token,
                    refreshToken = isMobileClient ? loginResponse.RefreshToken : null,
                    validTo = loginResponse.ValidTo,
                    isTwoFactorRequired = loginResponse.IsTwoFactorRequired,
                    permissions = loginResponse.Permissions,
                    user = loginResponse.User
                };
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(MicrosoftLogin), _logger);
            }
            catch (System.Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(MicrosoftLogin), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(MicrosoftLogin), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Resets the user's password using a verification OTP.
        /// </summary>
        [AllowAnonymous]
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequestDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { Email = dto.Email }, _logger, nameof(ResetPassword), watch);

                await _authService.ResetPasswordAsync(loggingProperties, dto, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.UserUpdateSuccess;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(ResetPassword), _logger);
            }
            catch (System.Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(ResetPassword), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(ResetPassword), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Revokes active session token from repository and deletes response cookie.
        /// </summary>
        //[Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout(CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, null, _logger, nameof(Logout), watch);

                var refreshToken = Request.Cookies["refreshToken"]
                    ?? Request.Headers["X-Refresh-Token"].FirstOrDefault();
                if (!string.IsNullOrEmpty(refreshToken))
                {
                    await _authService.LogoutAsync(loggingProperties, refreshToken, cancellationToken);
                }

                var isDev = _environment.IsDevelopment();
                // Delete cookie from the browser client (must match original cookie attributes exactly)
                Response.Cookies.Delete("refreshToken", new CookieOptions
                {
                    HttpOnly = true,
                    Secure = !isDev,
                    SameSite = isDev ? SameSiteMode.Lax : SameSiteMode.None,
                    Path = "/"
                });

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.SessionRevokedSuccess;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(Logout), _logger);
            }
            catch (System.Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(Logout), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(Logout), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError });
        }


        #region Private Method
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
        #endregion
    }
}
