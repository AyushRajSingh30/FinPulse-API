using leadtracker.Application.DTOs.Common;
using leadtracker.Application.DTOs.ResponseDto;
using leadtracker.Application.DTOs.ServerUsedDto;
using leadtracker.Application.Interfaces.Repositories;
using leadtracker.Application.Interfaces.Services;
using leadtracker.Infrastructure.Repositories;
using leadtracker.Application.Logging;
using leadtracker.Application.Services;
using leadtracker.Domain.Common;
using leadtracker.Domain.Entities;
using leadtracker.Domain.Enums;
using leadtracker.Domain.Exceptions;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using Moq;
using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using ILogger = Serilog.ILogger;
using ILoggerProvider = leadtracker.Application.Interfaces.Services.ILoggerProvider;

namespace leadtracker.Application.Tests.Services
{
    public class ReferenceTokenServiceTests
    {
        private readonly Mock<IUserRepository> _mockUserRepository;
        private readonly Mock<IRefreshTokenRepository> _mockRefreshTokenRepository;
        private readonly Mock<IJwtUtils> _mockJwtUtils;
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<IRolePermissionService> _mockRolePermissionService;
        private readonly Mock<ILogger> _mockLogger;
        private readonly Mock<IConfiguration> _mockConfiguration;
        private readonly Mock<IMongoClient> _mockMongoClient;
        private readonly Mock<IMongoDatabase> _mockMongoDatabase;
        private readonly Mock<IMongoCollection<RefreshToken>> _mockMongoCollection;
        private readonly Mock<IRolePermissionService> _mockRolePermissionService;
        private readonly ReferenceTokenService _service;

        public ReferenceTokenServiceTests()
        {
            _mockUserRepository = new Mock<IUserRepository>();
            _mockRefreshTokenRepository = new Mock<IRefreshTokenRepository>();
            _mockJwtUtils = new Mock<IJwtUtils>();
            _mockRolePermissionService = new Mock<IRolePermissionService>();
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockRolePermissionService = new Mock<IRolePermissionService>();
            _mockLogger = new Mock<ILogger>();
            _mockConfiguration = new Mock<IConfiguration>();
            _mockMongoClient = new Mock<IMongoClient>();
            _mockMongoDatabase = new Mock<IMongoDatabase>();
            _mockMongoCollection = new Mock<IMongoCollection<RefreshToken>>();

            _mockLogger
                .Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>()))
                .Returns(_mockLogger.Object);

            _mockLoggerProvider
                .Setup(p => p.GetLogger<ReferenceTokenService>())
                .Returns(_mockLogger.Object);

            _mockLoggerProvider
                .Setup(p => p.GetLogger<RefreshTokenRepository>())
                .Returns(_mockLogger.Object);

            _mockConfiguration
                .Setup(c => c[Constants.MongoDb.DatabaseName])
                .Returns("TestDb");

            _mockMongoClient
                .Setup(c => c.GetDatabase("TestDb", null))
                .Returns(_mockMongoDatabase.Object);

            _mockMongoDatabase
                .Setup(d => d.GetCollection<RefreshToken>("refreshToken", null))
                .Returns(_mockMongoCollection.Object);

            _service = new ReferenceTokenService(
                _mockRefreshTokenRepository.Object,
                _mockUserRepository.Object,
                _mockJwtUtils.Object,
                _mockLoggerProvider.Object,
                _mockRolePermissionService.Object
            );
        }

        [Fact]
        public async Task RefreshSessionAsync_ValidToken_ReturnsNewTokens()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var tokenString = "valid_refresh_token";
            var ipAddress = "127.0.0.1";
            var oldToken = new RefreshToken { Id = "t1", Token = tokenString, UserId = "u1", Expires = DateTime.UtcNow.AddMinutes(30) };
            var user = new Users { Id = "u1", Email = "test@user.com", IsLocked = false, Status = UserStatus.Active };

            var newTokenDto = new TokenDto { Token = "new_access_token", ValidTo = DateTime.UtcNow.AddMinutes(15) };
            var newRefreshToken = new RefreshToken { Token = "new_refresh_token" };

            var userDetailDto = new UserDetailDto { Id = "u1", Name = "Test User", Email = "test@user.com", CompanyName = "Acme Corp" };

            _mockRefreshTokenRepository
                .Setup(r => r.GetByTokenAsync(loggingProperties, tokenString, It.IsAny<CancellationToken>()))
                .ReturnsAsync(oldToken);

            _mockUserRepository
                .Setup(r => r.GetByIdAsync(loggingProperties, "u1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _mockUserRepository
                .Setup(r => r.GetUserDetailedByIdAsync(loggingProperties, "u1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(userDetailDto);

            _mockRefreshTokenRepository
                .Setup(r => r.DeleteByTokenAsync(loggingProperties, tokenString, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            _mockJwtUtils.Setup(j => j.GeneratedJwtToken(user)).Returns(newTokenDto);
            _mockJwtUtils.Setup(j => j.GenerateRefreshTokenAsync(ipAddress, user, oldToken.Expires, It.IsAny<CancellationToken>())).ReturnsAsync(newRefreshToken);
            _mockRefreshTokenRepository.Setup(r => r.CreateAsync(loggingProperties, newRefreshToken, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            // Act
            var result = await _service.RefreshSessionAsync(loggingProperties, tokenString, ipAddress, CancellationToken.None);

            // Assert
            Assert.Equal("new_access_token", result.Token);
            Assert.Equal("new_refresh_token", result.RefreshToken);
            Assert.NotNull(result.User);
            Assert.Equal("Test User", result.User.Name);
            Assert.Equal("Acme Corp", result.User.CompanyName);
            _mockRefreshTokenRepository.Verify(r => r.DeleteByTokenAsync(loggingProperties, tokenString, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task RefreshSessionAsync_ExpiredToken_ThrowsUnauthorized()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var tokenString = "expired_token";
            var expiredToken = new RefreshToken { Id = "t1", Token = tokenString, UserId = "u1", Expires = DateTime.UtcNow.AddMinutes(-30) };

            _mockRefreshTokenRepository
                .Setup(r => r.GetByTokenAsync(loggingProperties, tokenString, It.IsAny<CancellationToken>()))
                .ReturnsAsync(expiredToken);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() =>
                _service.RefreshSessionAsync(loggingProperties, tokenString, "127.0.0.1", CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
            Assert.Equal(AppMessage.InvalidSession, ex.Message);
        }

        [Fact]
        public async Task RefreshSessionAsync_LockedUser_ThrowsUnauthorized()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var tokenString = "valid_refresh_token";
            var oldToken = new RefreshToken { Id = "t1", Token = tokenString, UserId = "u1", Expires = DateTime.UtcNow.AddMinutes(30) };
            var user = new Users { Id = "u1", Email = "test@user.com", IsLocked = true };

            _mockRefreshTokenRepository
                .Setup(r => r.GetByTokenAsync(loggingProperties, tokenString, It.IsAny<CancellationToken>()))
                .ReturnsAsync(oldToken);

            _mockUserRepository
                .Setup(r => r.GetByIdAsync(loggingProperties, "u1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() =>
                _service.RefreshSessionAsync(loggingProperties, tokenString, "127.0.0.1", CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
            Assert.Equal(AppMessage.UserAccountLockedOrNotFound, ex.Message);
        }

        [Fact]
        public async Task RevokeSessionAsync_ValidToken_RemovesToken()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var tokenString = "token_to_delete";

            _mockRefreshTokenRepository
                .Setup(r => r.DeleteByTokenAsync(loggingProperties, tokenString, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            await _service.RevokeSessionAsync(loggingProperties, tokenString, CancellationToken.None);

            // Assert
            _mockRefreshTokenRepository.Verify(r => r.DeleteByTokenAsync(loggingProperties, tokenString, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task RevokeSessionAsync_ExceptionThrown_LogsAndReThrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var tokenString = "token_to_delete";

            _mockRefreshTokenRepository
                .Setup(r => r.DeleteByTokenAsync(loggingProperties, tokenString, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Database connection failure"));

            // Act & Assert
            var ex = await Assert.ThrowsAsync<Exception>(() =>
                _service.RevokeSessionAsync(loggingProperties, tokenString, CancellationToken.None));

            Assert.Equal("Database connection failure", ex.Message);
            _mockLogger.Verify(
                l => l.Error(It.IsAny<string>(), nameof(_service.RevokeSessionAsync), "Database connection failure"),
                Times.Once
            );
        }
    }
}
