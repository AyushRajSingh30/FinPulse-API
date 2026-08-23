using taskmanager.Api.Controllers;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Entities;
using taskmanager.Domain.Enums;
using taskmanager.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using ILogger = Serilog.ILogger;
using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

namespace taskmanager.Api.Tests.Controller
{
    public class AuthControllerTests
    {
        private readonly Mock<IAuthService> _mockAuthService;
        private readonly Mock<IUserService> _mockUserService;
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly Mock<Microsoft.Extensions.Configuration.IConfiguration> _mockConfiguration;
        private readonly Mock<Microsoft.Extensions.Hosting.IHostEnvironment> _mockHostEnvironment;
        private readonly AuthController _controller;

        public AuthControllerTests()
        {
            _mockAuthService = new Mock<IAuthService>();
            _mockUserService = new Mock<IUserService>();
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();
            _mockConfiguration = new Mock<Microsoft.Extensions.Configuration.IConfiguration>();
            _mockHostEnvironment = new Mock<Microsoft.Extensions.Hosting.IHostEnvironment>();

            _mockConfiguration.Setup(c => c[Constants.Jwt.RefreshTokenTtl]).Returns("2");
            _mockHostEnvironment.Setup(e => e.EnvironmentName).Returns("Development");

            _mockLogger
                .Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>()))
                .Returns(_mockLogger.Object);

            _mockLoggerProvider
                .Setup(p => p.GetLogger<AuthController>())
                .Returns(_mockLogger.Object);

            _controller = new AuthController(_mockLoggerProvider.Object, _mockAuthService.Object, _mockConfiguration.Object, _mockHostEnvironment.Object)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };
        }

        private void SetupHttpContext(string method, string path, string? refreshTokenCookie = null)
        {
            _controller.HttpContext.Request.Method = method;
            _controller.HttpContext.Request.Path = path;
            if (refreshTokenCookie != null)
            {
                _controller.HttpContext.Request.Headers.Append("Cookie", $"refreshToken={refreshTokenCookie}");
            }
        }

        [Fact]
        public async Task Login_Success_No2FA_ReturnsTokens()
        {
            // Arrange
            SetupHttpContext("POST", "/api/auth/login");
            var dto = new LoginRequestDto { Email = "user@test.com", Password = "password" };
            var loginResponse = new LoginResponseDto
            {
                IsTwoFactorRequired = false,
                Token = "jwt_token",
                RefreshToken = "refresh_token",
                ValidTo = DateTime.UtcNow.AddMinutes(15)
            };

            _mockAuthService
                .Setup(s => s.LoginAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(loginResponse);

            // Act
            var result = await _controller.Login(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);

            // Verify cookie is set
            var setCookieHeader = _controller.Response.Headers["Set-Cookie"].ToString();
            Assert.Contains("refreshToken=refresh_token", setCookieHeader);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var dataProp = value.GetType().GetProperty("data");

            var message = (string?)messageProp?.GetValue(value);
            var data = dataProp?.GetValue(value);

            Assert.Equal(AppMessage.LoginSuccess, message);
            Assert.NotNull(data);

            var token = data.GetType().GetProperty("token")?.GetValue(data) as string;
            var isTwoFactorRequired = (bool?)data.GetType().GetProperty("isTwoFactorRequired")?.GetValue(data);

            Assert.Equal("jwt_token", token);
            Assert.False(isTwoFactorRequired);
        }

        [Fact]
        public async Task Login_Success_With2FA_ReturnsOtpPrompt()
        {
            // Arrange
            SetupHttpContext("POST", "/api/auth/login");
            var dto = new LoginRequestDto { Email = "user@test.com", Password = "password" };
            var loginResponse = new LoginResponseDto
            {
                IsTwoFactorRequired = true
            };

            _mockAuthService
                .Setup(s => s.LoginAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(loginResponse);

            // Act
            var result = await _controller.Login(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var dataProp = value.GetType().GetProperty("data");

            var message = (string?)messageProp?.GetValue(value);
            var data = dataProp?.GetValue(value);

            Assert.Equal(AppMessage.OtpSentSuccess, message);
            Assert.NotNull(data);

            var isTwoFactorRequired = (bool?)data.GetType().GetProperty("isTwoFactorRequired")?.GetValue(data);
            Assert.True(isTwoFactorRequired);
        }

        [Fact]
        public async Task Login_UnauthorizedException_ReturnsUnauthorizedStatusCode()
        {
            // Arrange
            SetupHttpContext("POST", "/api/auth/login");
            var dto = new LoginRequestDto { Email = "user@test.com", Password = "password" };

            _mockAuthService
                .Setup(s => s.LoginAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.Unauthorized(AppMessage.InvalidCredentials));

            // Act
            var result = await _controller.Login(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.Unauthorized, objectResult.StatusCode);
        }

        [Fact]
        public async Task VerifyOtp_Success_ReturnsTokens()
        {
            // Arrange
            SetupHttpContext("POST", "/api/auth/verify-otp");
            var dto = new VerifyOtpRequestDto { Email = "user@test.com", OtpCode = "123456" };
            var loginResponse = new LoginResponseDto
            {
                IsTwoFactorRequired = false,
                Token = "jwt_token",
                RefreshToken = "refresh_token",
                ValidTo = DateTime.UtcNow.AddMinutes(15)
            };

            _mockAuthService
                .Setup(s => s.VerifyOtpAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(loginResponse);

            // Act
            var result = await _controller.VerifyOtp(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);

            // Verify cookie is set
            var setCookieHeader = _controller.Response.Headers["Set-Cookie"].ToString();
            Assert.Contains("refreshToken=refresh_token", setCookieHeader);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var dataProp = value.GetType().GetProperty("data");

            var message = (string?)messageProp?.GetValue(value);
            var data = dataProp?.GetValue(value);

            Assert.Equal(AppMessage.LoginSuccess, message);
            Assert.NotNull(data);

            var token = data.GetType().GetProperty("token")?.GetValue(data) as string;
            Assert.Equal("jwt_token", token);
        }

        [Fact]
        public async Task VerifyOtp_UnauthorizedException_ReturnsUnauthorizedStatusCode()
        {
            // Arrange
            SetupHttpContext("POST", "/api/auth/verify-otp");
            var dto = new VerifyOtpRequestDto { Email = "user@test.com", OtpCode = "123456" };

            _mockAuthService
                .Setup(s => s.VerifyOtpAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.Unauthorized(AppMessage.InvalidOtp));

            // Act
            var result = await _controller.VerifyOtp(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.Unauthorized, objectResult.StatusCode);
        }

        [Fact]
        public async Task Login_UnhandledException_ReturnsInternalServerError()
        {
            // Arrange
            SetupHttpContext("POST", "/api/auth/login");
            var dto = new LoginRequestDto { Email = "user@test.com", Password = "password" };
            _mockAuthService
                .Setup(s => s.LoginAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Internal DB issue"));

            // Act
            var result = await _controller.Login(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task VerifyOtp_UnhandledException_ReturnsInternalServerError()
        {
            // Arrange
            SetupHttpContext("POST", "/api/auth/verify-otp");
            var dto = new VerifyOtpRequestDto { Email = "user@test.com", OtpCode = "123456" };
            _mockAuthService
                .Setup(s => s.VerifyOtpAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Internal SMTP issue"));

            // Act
            var result = await _controller.VerifyOtp(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task Logout_ClearsCookieAndCallsLogout()
        {
            // Arrange
            SetupHttpContext("POST", "/api/auth/logout", "token_to_revoke");

            _mockAuthService
                .Setup(s => s.LogoutAsync(It.IsAny<LoggingProperties>(), "token_to_revoke", It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.Logout(CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);

            // Verify cookie is deleted/expired in Set-Cookie header
            var setCookieHeader = _controller.Response.Headers["Set-Cookie"].ToString();
            Assert.Contains("refreshToken=;", setCookieHeader);
            _mockAuthService.Verify(s => s.LogoutAsync(It.IsAny<LoggingProperties>(), "token_to_revoke", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Logout_NoCookie_ClearsCookieAndReturnsOk()
        {
            // Arrange
            SetupHttpContext("POST", "/api/auth/logout");

            // Act
            var result = await _controller.Logout(CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);

            var setCookieHeader = _controller.Response.Headers["Set-Cookie"].ToString();
            Assert.Contains("refreshToken=;", setCookieHeader);
            _mockAuthService.Verify(s => s.LogoutAsync(It.IsAny<LoggingProperties>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Logout_UnhandledException_ReturnsInternalServerError()
        {
            // Arrange
            SetupHttpContext("POST", "/api/auth/logout", "some_refresh");
            _mockAuthService
                .Setup(s => s.LogoutAsync(It.IsAny<LoggingProperties>(), "some_refresh", It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Database error"));

            // Act
            var result = await _controller.Logout(CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task Logout_AppExceptionThrown_ReturnsAppExceptionStatusCode()
        {
            // Arrange
            SetupHttpContext("POST", "/api/auth/logout", "some_refresh");
            _mockAuthService
                .Setup(s => s.LogoutAsync(It.IsAny<LoggingProperties>(), "some_refresh", It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.Unauthorized("Session already expired"));

            // Act
            var result = await _controller.Logout(CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.Unauthorized, objectResult.StatusCode);
        }

        [Fact]
        public async Task Register_Success_ReturnsCreated()
        {
            // Arrange
            SetupHttpContext("POST", "/api/Auth/register");
            var dto = new UserCreateDto { FName = "Jane", LName = "Doe", Email = "jane@example.com", Password = "password" };
            var createdUser = new UserResponseDto { Id = "555", Name = "Jane Doe", Email = "jane@example.com" };

            _mockAuthService
                .Setup(s => s.RegisterAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(createdUser);

            // Act
            var result = await _controller.Register(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.Created, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var dataProp = value.GetType().GetProperty("data");

            var message = (string?)messageProp?.GetValue(value);
            var data = (UserResponseDto?)dataProp?.GetValue(value);

            Assert.Equal(AppMessage.RegistrationSuccessOtpSent, message);
            Assert.NotNull(data);
            Assert.Equal("555", data.Id);
        }

        [Fact]
        public async Task Register_Conflict_ReturnsConflictStatus()
        {
            // Arrange
            SetupHttpContext("POST", "/api/Auth/register");
            var dto = new UserCreateDto { FName = "Jane", LName = "Doe", Email = "jane@example.com", Password = "password" };

            _mockAuthService
                .Setup(s => s.RegisterAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.Conflict("Email already taken"));

            // Act
            var result = await _controller.Register(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.Conflict, objectResult.StatusCode);
        }

        [Fact]
        public async Task Register_UnhandledException_ReturnsInternalServerError()
        {
            // Arrange
            SetupHttpContext("POST", "/api/Auth/register");
            var dto = new UserCreateDto { FName = "Jane", LName = "Doe", Email = "jane@example.com", Password = "password" };
            _mockAuthService
                .Setup(s => s.RegisterAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Failed to write user"));

            // Act
            var result = await _controller.Register(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task VerifyEmail_Success_ReturnsOk()
        {
            // Arrange
            SetupHttpContext("POST", "/api/Auth/verify-email");
            var dto = new VerifyOtpRequestDto { Email = "jane@example.com", OtpCode = "123456" };
            var loginResponse = new LoginResponseDto
            {
                Token = "access_token",
                ValidTo = DateTime.UtcNow.AddDays(1),
                RefreshToken = "refresh_token",
                IsTwoFactorRequired = false
            };

            _mockAuthService
                .Setup(s => s.VerifyEmailAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(loginResponse);

            // Act
            var result = await _controller.VerifyEmail(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var message = (string?)messageProp?.GetValue(value);
            Assert.Equal(AppMessage.EmailVerifiedSuccess, message);

            var dataProp = value.GetType().GetProperty("data");
            var dataValue = dataProp?.GetValue(value);
            Assert.NotNull(dataValue);

            var tokenProp = dataValue.GetType().GetProperty("token");
            var token = (string?)tokenProp?.GetValue(dataValue);
            Assert.Equal("access_token", token);
        }

        [Fact]
        public async Task VerifyEmail_InvalidOtp_ReturnsUnauthorized()
        {
            // Arrange
            SetupHttpContext("POST", "/api/Auth/verify-email");
            var dto = new VerifyOtpRequestDto { Email = "jane@example.com", OtpCode = "123456" };

            _mockAuthService
                .Setup(s => s.VerifyEmailAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.Unauthorized(AppMessage.InvalidOtp));

            // Act
            var result = await _controller.VerifyEmail(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.Unauthorized, objectResult.StatusCode);
        }

        [Fact]
        public async Task GoogleLogin_Success_ReturnsOk()
        {
            // Arrange
            SetupHttpContext("POST", "/api/Auth/google-login");
            var dto = new SocialLoginRequestDto { Provider = AuthProvider.Google, IdToken = "valid-google-token" };
            var loginResponse = new LoginResponseDto
            {
                Token = "google-jwt",
                RefreshToken = "google-refresh-token",
                ValidTo = DateTime.UtcNow.AddMinutes(15),
                IsTwoFactorRequired = false
            };

            _mockAuthService
                .Setup(s => s.SocialLoginAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(loginResponse);

            // Act
            var result = await _controller.GoogleLogin(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }

        [Fact]
        public async Task MicrosoftLogin_Success_ReturnsOk()
        {
            // Arrange
            SetupHttpContext("POST", "/api/Auth/microsoft-login");
            var dto = new SocialLoginRequestDto { Provider = AuthProvider.Microsoft, IdToken = "valid-microsoft-token" };
            var loginResponse = new LoginResponseDto
            {
                Token = "microsoft-jwt",
                RefreshToken = "microsoft-refresh-token",
                ValidTo = DateTime.UtcNow.AddMinutes(15),
                IsTwoFactorRequired = false
            };

            _mockAuthService
                .Setup(s => s.SocialLoginAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(loginResponse);

            // Act
            var result = await _controller.MicrosoftLogin(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }

        [Fact]
        public async Task ResendOtp_Success_Returns200()
        {
            SetupHttpContext("POST", "/api/Auth/resend-otp");
            var dto = new ResendOtpRequestDto { Email = "test@example.com" };

            _mockAuthService
                .Setup(s => s.ResendOtpAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var result = await _controller.ResendOtp(dto, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }

        [Fact]
        public async Task ResendOtp_AppException_ReturnsBadRequest()
        {
            SetupHttpContext("POST", "/api/Auth/resend-otp");
            var dto = new ResendOtpRequestDto { Email = "test@example.com" };

            _mockAuthService
                .Setup(s => s.ResendOtpAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.BadRequest("OTP limit reached"));

            var result = await _controller.ResendOtp(dto, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.BadRequest, objectResult.StatusCode);
        }

        [Fact]
        public async Task ResendOtp_UnhandledException_Returns500()
        {
            SetupHttpContext("POST", "/api/Auth/resend-otp");
            var dto = new ResendOtpRequestDto { Email = "test@example.com" };

            _mockAuthService
                .Setup(s => s.ResendOtpAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("System failure"));

            var result = await _controller.ResendOtp(dto, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task ResetPassword_Success_Returns200()
        {
            SetupHttpContext("POST", "/api/Auth/reset-password");
            var dto = new ResetPasswordRequestDto { Email = "test@example.com", OtpCode = "123456", Password = "NewPassword123!" };

            _mockAuthService
                .Setup(s => s.ResetPasswordAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var result = await _controller.ResetPassword(dto, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }

        [Fact]
        public async Task ResetPassword_AppException_ReturnsBadRequest()
        {
            SetupHttpContext("POST", "/api/Auth/reset-password");
            var dto = new ResetPasswordRequestDto { Email = "test@example.com" };

            _mockAuthService
                .Setup(s => s.ResetPasswordAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.BadRequest("Invalid OTP"));

            var result = await _controller.ResetPassword(dto, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.BadRequest, objectResult.StatusCode);
        }

        [Fact]
        public async Task ResetPassword_UnhandledException_Returns500()
        {
            SetupHttpContext("POST", "/api/Auth/reset-password");
            var dto = new ResetPasswordRequestDto { Email = "test@example.com" };

            _mockAuthService
                .Setup(s => s.ResetPasswordAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("System error"));

            var result = await _controller.ResetPassword(dto, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task GoogleLogin_AppException_ReturnsBadRequest()
        {
            SetupHttpContext("POST", "/api/Auth/google/login");
            var dto = new SocialLoginRequestDto { Provider = AuthProvider.Google, IdToken = "invalid-token" };

            _mockAuthService
                .Setup(s => s.SocialLoginAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.BadRequest("Invalid token"));

            var result = await _controller.GoogleLogin(dto, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.BadRequest, objectResult.StatusCode);
        }

        [Fact]
        public async Task GoogleLogin_UnhandledException_Returns500()
        {
            SetupHttpContext("POST", "/api/Auth/google/login");
            var dto = new SocialLoginRequestDto { Provider = AuthProvider.Google, IdToken = "token" };

            _mockAuthService
                .Setup(s => s.SocialLoginAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Google auth server down"));

            var result = await _controller.GoogleLogin(dto, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task MicrosoftLogin_AppException_ReturnsBadRequest()
        {
            SetupHttpContext("POST", "/api/Auth/microsoft/login");
            var dto = new SocialLoginRequestDto { Provider = AuthProvider.Microsoft, IdToken = "invalid-token" };

            _mockAuthService
                .Setup(s => s.SocialLoginAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.BadRequest("Invalid token"));

            var result = await _controller.MicrosoftLogin(dto, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.BadRequest, objectResult.StatusCode);
        }

        [Fact]
        public async Task MicrosoftLogin_UnhandledException_Returns500()
        {
            SetupHttpContext("POST", "/api/Auth/microsoft/login");
            var dto = new SocialLoginRequestDto { Provider = AuthProvider.Microsoft, IdToken = "token" };

            _mockAuthService
                .Setup(s => s.SocialLoginAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Microsoft auth server down"));

            var result = await _controller.MicrosoftLogin(dto, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task VerifyEmail_UnhandledException_Returns500()
        {
            SetupHttpContext("POST", "/api/Auth/verify-email");
            var dto = new VerifyOtpRequestDto { Email = "test@example.com" };

            _mockAuthService
                .Setup(s => s.VerifyEmailAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Server error"));

            var result = await _controller.VerifyEmail(dto, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task Register_UnhandledException_Returns500()
        {
            SetupHttpContext("POST", "/api/Auth/register");
            var dto = new UserCreateDto { Email = "test@example.com" };

            _mockAuthService
                .Setup(s => s.RegisterAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Database error"));

            var result = await _controller.Register(dto, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task VerifyOtp_UnhandledException_Returns500()
        {
            SetupHttpContext("POST", "/api/Auth/verify-otp");
            var dto = new VerifyOtpRequestDto { Email = "test@example.com" };

            _mockAuthService
                .Setup(s => s.VerifyOtpAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Server error"));

            var result = await _controller.VerifyOtp(dto, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task Logout_AppException_ReturnsBadRequest()
        {
            SetupHttpContext("POST", "/api/Auth/logout", refreshTokenCookie: "valid_token");

            _mockAuthService
                .Setup(s => s.LogoutAsync(It.IsAny<LoggingProperties>(), "valid_token", It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.BadRequest("Token expired"));

            var result = await _controller.Logout(CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.BadRequest, objectResult.StatusCode);
        }

        [Fact]
        public async Task Logout_UnhandledException_Returns500()
        {
            SetupHttpContext("POST", "/api/Auth/logout", refreshTokenCookie: "valid_token");

            _mockAuthService
                .Setup(s => s.LogoutAsync(It.IsAny<LoggingProperties>(), "valid_token", It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Database connection failure"));

            var result = await _controller.Logout(CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }
    }
}
