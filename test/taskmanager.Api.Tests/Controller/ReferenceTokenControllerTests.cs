using taskmanager.Api.Controllers;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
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
    public class ReferenceTokenControllerTests
    {
        private readonly Mock<IReferenceTokenService> _mockReferenceTokenService;
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly Mock<Microsoft.Extensions.Configuration.IConfiguration> _mockConfiguration;
        private readonly Mock<Microsoft.Extensions.Hosting.IHostEnvironment> _mockHostEnvironment;
        private readonly ReferenceTokenController _controller;

        public ReferenceTokenControllerTests()
        {
            _mockReferenceTokenService = new Mock<IReferenceTokenService>();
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
                .Setup(p => p.GetLogger<ReferenceTokenController>())
                .Returns(_mockLogger.Object);

            _controller = new ReferenceTokenController(_mockLoggerProvider.Object, _mockReferenceTokenService.Object, _mockConfiguration.Object, _mockHostEnvironment.Object)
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
        public async Task Refresh_Success_SetsCookieAndReturnsToken()
        {
            // Arrange
            SetupHttpContext("POST", "/api/ReferenceToken/refresh", "old_refresh");
            var serviceResult = new LoginResponseDto
            {
                IsTwoFactorRequired = false,
                Token = "new_jwt",
                RefreshToken = "new_refresh",
                ValidTo = DateTime.UtcNow.AddMinutes(15)
            };

            _mockReferenceTokenService
                .Setup(s => s.RefreshSessionAsync(It.IsAny<LoggingProperties>(), "old_refresh", It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(serviceResult);

            // Act
            var result = await _controller.Refresh(CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);

            // Verify cookie headers in response
            var setCookieHeader = _controller.Response.Headers["Set-Cookie"].ToString();
            Assert.Contains("refreshToken=new_refresh", setCookieHeader);

            var value = objectResult.Value;
            Assert.NotNull(value);
            var dataProp = value.GetType().GetProperty("data");
            Assert.NotNull(dataProp);
            var dataVal = dataProp.GetValue(value);
            Assert.NotNull(dataVal);
            var tokenVal = dataVal.GetType().GetProperty("token")?.GetValue(dataVal) as string;
            Assert.Equal("new_jwt", tokenVal);
        }

        [Fact]
        public async Task Refresh_NoCookie_ReturnsUnauthorized()
        {
            // Arrange
            SetupHttpContext("POST", "/api/ReferenceToken/refresh");

            // Act
            var result = await _controller.Refresh(CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.Unauthorized, objectResult.StatusCode);
        }


        [Fact]
        public async Task Refresh_UnhandledException_ReturnsInternalServerError()
        {
            // Arrange
            SetupHttpContext("POST", "/api/ReferenceToken/refresh", "some_refresh");
            _mockReferenceTokenService
                .Setup(s => s.RefreshSessionAsync(It.IsAny<LoggingProperties>(), "some_refresh", It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Database error"));

            // Act
            var result = await _controller.Refresh(CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task Revoke_Success_DeletesCookieAndReturnsOk()
        {
            // Arrange
            SetupHttpContext("POST", "/api/ReferenceToken/revoke", "valid_refresh_token");
            _mockReferenceTokenService
                .Setup(s => s.RevokeSessionAsync(It.IsAny<LoggingProperties>(), "valid_refresh_token", It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.Revoke(CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);
            var messageProp = value.GetType().GetProperty("message");
            Assert.NotNull(messageProp);
            Assert.Equal(AppMessage.SessionRevokedSuccess, messageProp.GetValue(value) as string);

            _mockReferenceTokenService.Verify(
                s => s.RevokeSessionAsync(It.IsAny<LoggingProperties>(), "valid_refresh_token", It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task Revoke_NoCookie_ReturnsUnauthorized()
        {
            // Arrange
            SetupHttpContext("POST", "/api/ReferenceToken/revoke");

            // Act
            var result = await _controller.Revoke(CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.Unauthorized, objectResult.StatusCode);

            _mockReferenceTokenService.Verify(
                s => s.RevokeSessionAsync(It.IsAny<LoggingProperties>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task Revoke_ServiceThrowsAppException_ReturnsMatchingStatusCode()
        {
            // Arrange
            SetupHttpContext("POST", "/api/ReferenceToken/revoke", "expired_token");
            _mockReferenceTokenService
                .Setup(s => s.RevokeSessionAsync(It.IsAny<LoggingProperties>(), "expired_token", It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.Unauthorized(AppMessage.InvalidSession));

            // Act
            var result = await _controller.Revoke(CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.Unauthorized, objectResult.StatusCode);
        }

        [Fact]
        public async Task Revoke_UnhandledException_ReturnsInternalServerError()
        {
            // Arrange
            SetupHttpContext("POST", "/api/ReferenceToken/revoke", "some_token");
            _mockReferenceTokenService
                .Setup(s => s.RevokeSessionAsync(It.IsAny<LoggingProperties>(), "some_token", It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Database connection lost"));

            // Act
            var result = await _controller.Revoke(CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }
    }
}
