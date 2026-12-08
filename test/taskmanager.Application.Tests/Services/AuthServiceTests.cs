using AutoMapper;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.DTOs.ServerUsedDto;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Infrastructure.Repositories;
using taskmanager.Application.Logging;
using taskmanager.Application.Services;
using taskmanager.Domain.Common;
using taskmanager.Domain.Entities;
using taskmanager.Domain.Enums;
using taskmanager.Domain.Exceptions;
using taskmanager.Infrastructure.Encryption;
using taskmanager.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using Moq;
using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using ILogger = Serilog.ILogger;
using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

namespace taskmanager.Application.Tests.Services
{
    public class AuthServiceTests
    {
        private readonly Mock<IUserRepository> _mockUserRepository;
        private readonly Mock<ICompanyRepository> _mockCompanyRepository;
        private readonly Mock<IRefreshTokenRepository> _mockRefreshTokenRepository;
        private readonly Mock<IUserOtpRepository> _mockUserOtpRepository;
        private readonly Mock<IUserService> _mockUserService;
        private readonly Mock<IEncryption> _mockEncryption;
        private readonly Mock<IEmailService> _mockEmailService;
        private readonly Mock<IJwtUtils> _mockJwtUtils;
        private readonly Mock<IReferenceTokenService> _mockReferenceTokenService;
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly Mock<IConfiguration> _mockConfiguration;
        private readonly Mock<ISocialTokenValidator> _mockGoogleValidator;
        private readonly Mock<ISocialTokenValidator> _mockMicrosoftValidator;
        private readonly Mock<IMongoClient> _mockMongoClient;
        private readonly Mock<IMongoDatabase> _mockMongoDatabase;
        private readonly Mock<IMongoCollection<RefreshToken>> _mockMongoCollection;
        private readonly Mock<IMapper> _mockMapper;
        private readonly Mock<IRolePermissionService> _mockRolePermissionService;
        private readonly AuthService _service;

        public AuthServiceTests()
        {
            _mockUserRepository = new Mock<IUserRepository>();
            _mockCompanyRepository = new Mock<ICompanyRepository>();
            _mockRefreshTokenRepository = new Mock<IRefreshTokenRepository>();
            _mockUserOtpRepository = new Mock<IUserOtpRepository>();
            _mockUserService = new Mock<IUserService>();
            _mockEncryption = new Mock<IEncryption>();
            _mockEmailService = new Mock<IEmailService>();
            _mockJwtUtils = new Mock<IJwtUtils>();
            _mockReferenceTokenService = new Mock<IReferenceTokenService>();
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();
            _mockConfiguration = new Mock<IConfiguration>();
            _mockMongoClient = new Mock<IMongoClient>();
            _mockMongoDatabase = new Mock<IMongoDatabase>();
            _mockMongoCollection = new Mock<IMongoCollection<RefreshToken>>();
            _mockMapper = new Mock<IMapper>();
            _mockRolePermissionService = new Mock<IRolePermissionService>();

            _mockMapper.Setup(m => m.Map<Users>(It.IsAny<UserCreateDto>()))
                .Returns((UserCreateDto dto) => new Users
                {
                    FName = dto.FName,
                    LName = dto.LName,
                    Email = dto.Email,
                    PhoneCode = dto.PhoneCode,
                    PhoneNumber = dto.PhoneNumber
                });

            _mockMapper.Setup(m => m.Map<UserResponseDto>(It.IsAny<Users>()))
                .Returns((Users u) => new UserResponseDto
                {
                    Id = u.Id,
                    Name = $"{u.FName} {u.LName}".Trim(),
                    Email = u.Email,
                    Role = u.Role,
                    Status = u.Status
                });

            _mockLogger
                .Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>()))
                .Returns(_mockLogger.Object);

            _mockLoggerProvider
                .Setup(p => p.GetLogger<AuthService>())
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

            _mockEncryption
                .Setup(e => e.EncryptString(It.IsAny<string>()))
                .Returns((string p) => p + "_encrypted");

            _mockGoogleValidator = new Mock<ISocialTokenValidator>();
            _mockGoogleValidator.Setup(v => v.ProviderName).Returns("Google");

            _mockMicrosoftValidator = new Mock<ISocialTokenValidator>();
            _mockMicrosoftValidator.Setup(v => v.ProviderName).Returns("Microsoft");

            var socialValidators = new List<ISocialTokenValidator> { _mockGoogleValidator.Object, _mockMicrosoftValidator.Object };

            _service = new AuthService(
                _mockUserRepository.Object,
                _mockCompanyRepository.Object,
                _mockRefreshTokenRepository.Object,
                _mockUserOtpRepository.Object,
                _mockUserService.Object,
                _mockEmailService.Object,
                _mockEncryption.Object,
                _mockJwtUtils.Object,
                _mockReferenceTokenService.Object,
                _mockLoggerProvider.Object,
                _mockConfiguration.Object,
                socialValidators,
                _mockMapper.Object,
                _mockRolePermissionService.Object
            );
        }

        [Fact]
        public async Task LoginAsync_ValidCredentials_No2FA_ReturnsTokens()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new LoginRequestDto { Email = "user@test.com", Password = "password" };
            var user = new Users { Id = "1", Email = request.Email, Password = "password_encrypted", TwoFactorEnabled = false, Status = UserStatus.Active };
            var tokenDto = new TokenDto { Token = "access_token", ValidTo = DateTime.UtcNow.AddDays(1) };
            var refreshToken = new RefreshToken { Token = "refresh_token" };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _mockJwtUtils.Setup(j => j.GeneratedJwtToken(user)).Returns(tokenDto);
            _mockJwtUtils.Setup(j => j.GenerateRefreshTokenAsync("127.0.0.1", user, It.IsAny<DateTime?>(), It.IsAny<CancellationToken>())).ReturnsAsync(refreshToken);
            _mockRefreshTokenRepository.Setup(r => r.CreateAsync(loggingProperties, refreshToken, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            // Act
            var result = await _service.LoginAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None);

            // Assert
            Assert.False(result.IsTwoFactorRequired);
            Assert.Equal("access_token", result.Token);
            Assert.Equal("refresh_token", result.RefreshToken);
        }

        [Fact]
        public async Task LoginAsync_ValidCredentials_With2FA_TriggersOtpAndEmail()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new LoginRequestDto { Email = "user@test.com", Password = "password" };
            var user = new Users { Id = "1", Email = request.Email, Password = "password_encrypted", TwoFactorEnabled = true, Status = UserStatus.Active };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _mockUserOtpRepository
                .Setup(o => o.DeleteByUserIdAsync(loggingProperties, "1", It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            _mockUserOtpRepository
                .Setup(o => o.CreateAsync(loggingProperties, It.IsAny<UserOtp>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _service.LoginAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None);

            // Assert
            Assert.True(result.IsTwoFactorRequired);
            Assert.Null(result.Token);
            _mockUserOtpRepository.Verify(o => o.DeleteByUserIdAsync(loggingProperties, "1", It.IsAny<CancellationToken>()), Times.Once);
            _mockUserOtpRepository.Verify(o => o.CreateAsync(loggingProperties, It.Is<UserOtp>(otp => otp.UserId == "1" && otp.IpAddress == "127.0.0.1"), It.IsAny<CancellationToken>()), Times.Once);
            _mockEmailService.Verify(e => e.SendOtpEmailAsync(loggingProperties, user.Email, It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task LoginAsync_IncorrectPasswordFiveTimes_LocksAccount()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new LoginRequestDto { Email = "user@test.com", Password = "wrong_password" };
            var user = new Users { Id = "1", Email = request.Email, Password = "password_encrypted", NumberOfAttempts = 4, IsLocked = false, Status = UserStatus.Active };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() => _service.LoginAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None));
            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
            Assert.Equal(AppMessage.AccountLocked, ex.Message);
            Assert.True(user.IsLocked);
        }

        [Fact]
        public async Task LoginAsync_PendingStatus_ThrowsUnauthorized()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new LoginRequestDto { Email = "user@test.com", Password = "password" };
            var user = new Users { Id = "1", Email = request.Email, Password = "password_encrypted", TwoFactorEnabled = false, Status = UserStatus.IsPending };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() => _service.LoginAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None));
            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
            Assert.Equal(AppMessage.EmailNotVerified, ex.Message);
        }

        [Fact]
        public async Task LoginAsync_InactiveStatus_ThrowsUnauthorized()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new LoginRequestDto { Email = "user@test.com", Password = "password" };
            var user = new Users { Id = "1", Email = request.Email, Password = "password_encrypted", TwoFactorEnabled = false, Status = UserStatus.InActive };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() => _service.LoginAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None));
            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
            Assert.Equal(AppMessage.UserNotActive, ex.Message);
        }

        [Fact]
        public async Task VerifyOtpAsync_ValidOtp_ReturnsTokens()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new VerifyOtpRequestDto { Email = "user@test.com", OtpCode = "123456" };
            var user = new Users { Id = "1", Email = request.Email, IsLocked = false, Status = UserStatus.Active };
            var userOtp = new UserOtp { Id = "otp1", UserId = "1", OtpCode = "123456", OtpExpiry = DateTime.UtcNow.AddMinutes(5), IpAddress = "127.0.0.1" };
            var tokenDto = new TokenDto { Token = "access_token", ValidTo = DateTime.UtcNow.AddDays(1) };
            var refreshToken = new RefreshToken { Token = "refresh_token" };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _mockUserOtpRepository
                .Setup(o => o.GetActiveOtpByUserIdAsync(loggingProperties, "1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(userOtp);

            _mockUserOtpRepository
                .Setup(o => o.DeleteAsync(loggingProperties, "otp1", It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            _mockJwtUtils.Setup(j => j.GeneratedJwtToken(user)).Returns(tokenDto);
            _mockJwtUtils.Setup(j => j.GenerateRefreshTokenAsync("127.0.0.1", user, It.IsAny<DateTime?>(), It.IsAny<CancellationToken>())).ReturnsAsync(refreshToken);
            _mockRefreshTokenRepository.Setup(r => r.CreateAsync(loggingProperties, refreshToken, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            // Act
            var result = await _service.VerifyOtpAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None);

            // Assert
            Assert.False(result.IsTwoFactorRequired);
            Assert.Equal("access_token", result.Token);
            Assert.Equal("refresh_token", result.RefreshToken);
            _mockUserOtpRepository.Verify(o => o.DeleteAsync(loggingProperties, "otp1", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task VerifyOtpAsync_IpMismatch_ThrowsUnauthorized()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new VerifyOtpRequestDto { Email = "user@test.com", OtpCode = "123456" };
            var user = new Users { Id = "1", Email = request.Email, IsLocked = false, Status = UserStatus.Active };
            var userOtp = new UserOtp { Id = "otp1", UserId = "1", OtpCode = "123456", OtpExpiry = DateTime.UtcNow.AddMinutes(5), IpAddress = "192.168.1.1" };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _mockUserOtpRepository
                .Setup(o => o.GetActiveOtpByUserIdAsync(loggingProperties, "1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(userOtp);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() => _service.VerifyOtpAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None));
            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
            Assert.Equal(AppMessage.InvalidRequestOrigin, ex.Message);
        }

        [Fact]
        public async Task VerifyOtpAsync_OtpAttemptsExceeded_DeletesOtpAndThrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new VerifyOtpRequestDto { Email = "user@test.com", OtpCode = "wrong" };
            var user = new Users { Id = "1", Email = request.Email, IsLocked = false, Status = UserStatus.Active };
            var userOtp = new UserOtp { Id = "otp1", UserId = "1", OtpCode = "123456", OtpExpiry = DateTime.UtcNow.AddMinutes(5), IpAddress = "127.0.0.1", Attempts = 2 };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _mockUserOtpRepository
                .Setup(o => o.GetActiveOtpByUserIdAsync(loggingProperties, "1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(userOtp);

            _mockUserOtpRepository
                .Setup(o => o.DeleteAsync(loggingProperties, "otp1", It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() => _service.VerifyOtpAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None));
            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
            Assert.Equal(AppMessage.OtpAttemptsExceeded, ex.Message);
            _mockUserOtpRepository.Verify(o => o.DeleteAsync(loggingProperties, "otp1", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task VerifyOtpAsync_WrongOtp_IncrementsAttemptsAndThrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new VerifyOtpRequestDto { Email = "user@test.com", OtpCode = "wrong" };
            var user = new Users { Id = "1", Email = request.Email, IsLocked = false, Status = UserStatus.Active };
            var userOtp = new UserOtp { Id = "otp1", UserId = "1", OtpCode = "123456", OtpExpiry = DateTime.UtcNow.AddMinutes(5), IpAddress = "127.0.0.1", Attempts = 0 };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _mockUserOtpRepository
                .Setup(o => o.GetActiveOtpByUserIdAsync(loggingProperties, "1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(userOtp);

            _mockUserOtpRepository
                .Setup(o => o.UpdateAsync(loggingProperties, userOtp, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() => _service.VerifyOtpAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None));
            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
            Assert.Equal(AppMessage.InvalidOtp, ex.Message);
            Assert.Equal(1, userOtp.Attempts);
            _mockUserOtpRepository.Verify(o => o.UpdateAsync(loggingProperties, userOtp, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task VerifyOtpAsync_PendingStatus_ThrowsUnauthorized()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new VerifyOtpRequestDto { Email = "user@test.com", OtpCode = "123456" };
            var user = new Users { Id = "1", Email = request.Email, IsLocked = false, Status = UserStatus.IsPending };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() => _service.VerifyOtpAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None));
            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
            Assert.Equal(AppMessage.EmailNotVerified, ex.Message);
        }

        [Fact]
        public async Task VerifyOtpAsync_InactiveStatus_ThrowsUnauthorized()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new VerifyOtpRequestDto { Email = "user@test.com", OtpCode = "123456" };
            var user = new Users { Id = "1", Email = request.Email, IsLocked = false, Status = UserStatus.InActive };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() => _service.VerifyOtpAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None));
            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
            Assert.Equal(AppMessage.UserNotActive, ex.Message);
        }

        [Fact]
        public async Task LoginAsync_ExceptionThrown_LogsAndRethrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new LoginRequestDto { Email = "user@test.com", Password = "password" };
            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Database connection failure"));

            // Act & Assert
            var ex = await Assert.ThrowsAsync<Exception>(() =>
                _service.LoginAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None));

            Assert.Equal("Database connection failure", ex.Message);
            _mockLogger.Verify(
                l => l.Error(It.IsAny<string>(), nameof(_service.LoginAsync), "Database connection failure"),
                Times.Once
            );
        }

        [Fact]
        public async Task VerifyOtpAsync_ExceptionThrown_LogsAndRethrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new VerifyOtpRequestDto { Email = "user@test.com", OtpCode = "123456" };
            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Database connection failure"));

            // Act & Assert
            var ex = await Assert.ThrowsAsync<Exception>(() =>
                _service.VerifyOtpAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None));

            Assert.Equal("Database connection failure", ex.Message);
            _mockLogger.Verify(
                l => l.Error(It.IsAny<string>(), nameof(_service.VerifyOtpAsync), "Database connection failure"),
                Times.Once
            );
        }

        [Fact]
        public async Task LogoutAsync_Successful_CallsRevokeSession()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var refreshToken = "some_refresh_token";

            _mockReferenceTokenService
                .Setup(s => s.RevokeSessionAsync(loggingProperties, refreshToken, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            await _service.LogoutAsync(loggingProperties, refreshToken, CancellationToken.None);

            // Assert
            _mockReferenceTokenService.Verify(s => s.RevokeSessionAsync(loggingProperties, refreshToken, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task LogoutAsync_ExceptionThrown_LogsAndRethrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var refreshToken = "some_refresh_token";

            _mockReferenceTokenService
                .Setup(s => s.RevokeSessionAsync(loggingProperties, refreshToken, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Database connection failure"));

            // Act & Assert
            var ex = await Assert.ThrowsAsync<Exception>(() =>
                _service.LogoutAsync(loggingProperties, refreshToken, CancellationToken.None));

            Assert.Equal("Database connection failure", ex.Message);
            _mockLogger.Verify(
                l => l.Error(It.IsAny<string>(), nameof(_service.LogoutAsync), "Database connection failure"),
                Times.Once
            );
        }

        [Fact]
        public async Task RegisterAsync_Success_CreatesUserGeneratesOtpAndSendsEmail()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var dto = new UserCreateDto { FName = "Jane", LName = "Doe", Email = "jane@example.com", Password = "secretPassword" };

            _mockUserService
                .Setup(s => s.GetByEmailAsync(loggingProperties, dto.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Users?)null);

            _mockUserService
                .Setup(s => s.CreateUserAsync(loggingProperties, It.IsAny<Users>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LoggingProperties lp, Users u, CancellationToken ct) => u);

            _mockUserOtpRepository
                .Setup(r => r.CreateAsync(loggingProperties, It.IsAny<UserOtp>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            _mockEmailService
                .Setup(e => e.SendOtpEmailAsync(loggingProperties, dto.Email, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _service.RegisterAsync(loggingProperties, dto, "127.0.0.1", CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Jane Doe", result.Name);
            Assert.Equal("jane@example.com", result.Email);
            Assert.Equal(UserStatus.IsPending, result.Status);

            _mockUserService.Verify(s => s.GetByEmailAsync(loggingProperties, dto.Email, It.IsAny<CancellationToken>()), Times.Once);
            _mockUserService.Verify(s => s.CreateUserAsync(loggingProperties, It.IsAny<Users>(), It.IsAny<CancellationToken>()), Times.Once);
            _mockUserOtpRepository.Verify(r => r.CreateAsync(loggingProperties, It.IsAny<UserOtp>(), It.IsAny<CancellationToken>()), Times.Once);
            _mockEmailService.Verify(e => e.SendOtpEmailAsync(loggingProperties, dto.Email, It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task RegisterAsync_EmailConflict_ThrowsAppExceptionConflict()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var dto = new UserCreateDto { FName = "Jane", LName = "Doe", Email = "jane@example.com", Password = "secretPassword" };
            var existingUser = new Users { Id = "999", Email = "jane@example.com" };

            _mockUserService
                .Setup(s => s.GetByEmailAsync(loggingProperties, dto.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingUser);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<AppException>(() =>
                _service.RegisterAsync(loggingProperties, dto, "127.0.0.1", CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Conflict, exception.StatusCode);
            Assert.Equal(string.Format(AppMessage.UserEmailConflictFormat, dto.Email), exception.Message);
        }

        [Fact]
        public async Task VerifyEmailAsync_Success_ReturnsTokens()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new VerifyOtpRequestDto { Email = "jane@example.com", OtpCode = "123456" };
            var user = new Users { Id = "1", Email = request.Email, IsLocked = false, Status = UserStatus.Active };
            var tokenDto = new TokenDto { Token = "access_token", ValidTo = DateTime.UtcNow.AddDays(1) };
            var refreshToken = new RefreshToken { Token = "refresh_token" };

            _mockUserService
                .Setup(s => s.VerifyEmailAsync(loggingProperties, request, "127.0.0.1", It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _mockJwtUtils.Setup(j => j.GeneratedJwtToken(user)).Returns(tokenDto);
            _mockJwtUtils.Setup(j => j.GenerateRefreshTokenAsync("127.0.0.1", user, It.IsAny<DateTime?>(), It.IsAny<CancellationToken>())).ReturnsAsync(refreshToken);
            _mockRefreshTokenRepository.Setup(r => r.CreateAsync(loggingProperties, refreshToken, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            // Act
            var result = await _service.VerifyEmailAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.False(result.IsTwoFactorRequired);
            Assert.Equal("access_token", result.Token);
            Assert.Equal("refresh_token", result.RefreshToken);

            _mockUserService.Verify(s => s.VerifyEmailAsync(loggingProperties, request, "127.0.0.1", It.IsAny<CancellationToken>()), Times.Once);
            _mockUserRepository.Verify(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task SocialLoginAsync_GoogleProvider_Succeeds()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var dto = new SocialLoginRequestDto { Provider = AuthProvider.Google, IdToken = "google-token" };
            var userInfo = new SocialUserInfo { Email = "google@test.com", Name = "Google User", ProviderUserId = "sub123" };
            var user = new Users { Id = "1", Email = "google@test.com", FName = "Google", LName = "User", Status = UserStatus.Active };

            _mockGoogleValidator
                .Setup(v => v.ValidateTokenAsync(dto.IdToken, It.IsAny<CancellationToken>()))
                .ReturnsAsync(userInfo);

            _mockUserService
                .Setup(s => s.GetByEmailAsync(loggingProperties, userInfo.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            var tokenDto = new TokenDto { Token = "jwt-token", ValidTo = System.DateTime.UtcNow.AddMinutes(15) };
            _mockJwtUtils
                .Setup(j => j.GeneratedJwtToken(user))
                .Returns(tokenDto);

            var refreshToken = new RefreshToken { Token = "ref-token", UserId = user.Id };
            _mockJwtUtils
                .Setup(j => j.GenerateRefreshTokenAsync("127.0.0.1", user, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(refreshToken);

            // Act
            var result = await _service.SocialLoginAsync(loggingProperties, dto, "127.0.0.1", CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("jwt-token", result.Token);
            _mockUserRepository.Verify(r => r.UpdateAsync(loggingProperties, user, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task SocialLoginAsync_NewUser_AssignsExternalCompanyAndUser()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var dto = new SocialLoginRequestDto { Provider = AuthProvider.Google, IdToken = "google-token" };
            var userInfo = new SocialUserInfo { Email = "newgoogle@test.com", Name = "New GoogleUser", ProviderUserId = "sub456" };

            _mockConfiguration.Setup(c => c[Constants.SystemUsers.ExternalUser]).Returns("external-user-id");
            _mockConfiguration.Setup(c => c[Constants.SystemUsers.ExternalCompanyId]).Returns("external-company-id");

            _mockGoogleValidator
                .Setup(v => v.ValidateTokenAsync(dto.IdToken, It.IsAny<CancellationToken>()))
                .ReturnsAsync(userInfo);

            _mockUserService
                .Setup(s => s.GetByEmailAsync(loggingProperties, userInfo.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Users?)null);

            Users? createdUser = null;
            _mockUserService
                .Setup(s => s.CreateUserAsync(loggingProperties, It.IsAny<Users>(), It.IsAny<CancellationToken>()))
                .Callback<LoggingProperties, Users, CancellationToken>((lp, u, ct) => createdUser = u)
                .ReturnsAsync(new Users { Id = "new-id", Email = userInfo.Email });

            var tokenDto = new TokenDto { Token = "jwt-token", ValidTo = DateTime.UtcNow.AddMinutes(15) };
            _mockJwtUtils
                .Setup(j => j.GeneratedJwtToken(It.IsAny<Users>()))
                .Returns(tokenDto);

            var refreshToken = new RefreshToken { Token = "ref-token", UserId = "new-id" };
            _mockJwtUtils
                .Setup(j => j.GenerateRefreshTokenAsync("127.0.0.1", It.IsAny<Users>(), null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(refreshToken);

            // Act
            var result = await _service.SocialLoginAsync(loggingProperties, dto, "127.0.0.1", CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.NotNull(createdUser);
            Assert.Equal("external-user-id", createdUser.CreatedBy);
            Assert.Equal("external-company-id", createdUser.CompanyId);
            Assert.Contains(AuthProvider.Google.ToString(), createdUser.LinkedProviders);
            Assert.Equal("sub456", createdUser.ExternalProviderIds[AuthProvider.Google.ToString()]);
        }

        [Fact]
        public async Task SocialLoginAsync_ExistingLocalUser_LinksGoogleWithoutOverwritingAuthProvider()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var dto = new SocialLoginRequestDto { Provider = AuthProvider.Google, IdToken = "google-token" };
            var userInfo = new SocialUserInfo
            {
                Email = "local@test.com",
                Name = "Local User",
                ProviderUserId = "sub789",
                ProfilePicture = "https://google.com/pic.jpg"
            };
            var user = new Users
            {
                Id = "user-local-1",
                Email = "local@test.com",
                FName = "Local",
                LName = "User",
                Status = UserStatus.Active,
                AuthProvider = AuthProvider.Local,
                LinkedProviders = new List<string> { AuthProvider.Local.ToString() },
                ProfilePicture = "https://custom.com/avatar.jpg"
            };

            _mockGoogleValidator
                .Setup(v => v.ValidateTokenAsync(dto.IdToken, It.IsAny<CancellationToken>()))
                .ReturnsAsync(userInfo);

            _mockUserService
                .Setup(s => s.GetByEmailAsync(loggingProperties, userInfo.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            var tokenDto = new TokenDto { Token = "jwt-token", ValidTo = System.DateTime.UtcNow.AddMinutes(15) };
            _mockJwtUtils
                .Setup(j => j.GeneratedJwtToken(user))
                .Returns(tokenDto);

            var refreshToken = new RefreshToken { Token = "ref-token", UserId = user.Id };
            _mockJwtUtils
                .Setup(j => j.GenerateRefreshTokenAsync("127.0.0.1", user, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(refreshToken);

            // Act
            var result = await _service.SocialLoginAsync(loggingProperties, dto, "127.0.0.1", CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(AuthProvider.Local, user.AuthProvider);
            Assert.Contains(AuthProvider.Local.ToString(), user.LinkedProviders);
            Assert.Contains(AuthProvider.Google.ToString(), user.LinkedProviders);
            Assert.Equal("sub789", user.ExternalProviderIds[AuthProvider.Google.ToString()]);
            Assert.Equal("https://custom.com/avatar.jpg", user.ProfilePicture);
            _mockUserRepository.Verify(r => r.UpdateAsync(loggingProperties, user, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ResendOtpAsync_UserNotFound_ThrowsAppExceptionUnauthorized()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new ResendOtpRequestDto { Email = "nonexistent@test.com" };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Users?)null);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() =>
                _service.ResendOtpAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
            Assert.Equal(AppMessage.UserNotFound, ex.Message);
        }

        [Fact]
        public async Task ResendOtpAsync_UserLocked_ThrowsAppExceptionUnauthorized()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new ResendOtpRequestDto { Email = "locked@test.com" };
            var user = new Users { Id = "1", Email = "locked@test.com", IsLocked = true };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() =>
                _service.ResendOtpAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
            Assert.Equal(AppMessage.AccountLocked, ex.Message);
        }

        [Fact]
        public async Task ResendOtpAsync_UserInactive_ThrowsAppExceptionUnauthorized()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new ResendOtpRequestDto { Email = "inactive@test.com" };
            var user = new Users { Id = "1", Email = "inactive@test.com", Status = UserStatus.InActive };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() =>
                _service.ResendOtpAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
            Assert.Equal(AppMessage.UserNotActive, ex.Message);
        }

        [Fact]
        public async Task ResendOtpAsync_Success_DeletesActiveOtpsAndGeneratesNewOne()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new ResendOtpRequestDto { Email = "success@test.com" };
            var user = new Users { Id = "1", Email = "success@test.com", Status = UserStatus.Active };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act
            await _service.ResendOtpAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None);

            // Assert
            _mockUserOtpRepository.Verify(r => r.DeleteByUserIdAsync(loggingProperties, user.Id, It.IsAny<CancellationToken>()), Times.Once);
            _mockUserOtpRepository.Verify(r => r.CreateAsync(loggingProperties, It.Is<UserOtp>(o => o.UserId == user.Id && o.IpAddress == "127.0.0.1"), It.IsAny<CancellationToken>()), Times.Once);
            _mockEmailService.Verify(e => e.SendOtpEmailAsync(loggingProperties, user.Email, It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ResetPasswordAsync_UserNotFound_ThrowsAppExceptionUnauthorized()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new ResetPasswordRequestDto { Email = "nonexistent@test.com", Password = "newPassword", OtpCode = "123456" };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Users?)null);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() =>
                _service.ResetPasswordAsync(loggingProperties, request, CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
            Assert.Equal(AppMessage.InvalidCredentials, ex.Message);
        }

        [Fact]
        public async Task ResetPasswordAsync_UserInactive_ThrowsAppExceptionUnauthorized()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new ResetPasswordRequestDto { Email = "inactive@test.com", Password = "newPassword", OtpCode = "123456" };
            var user = new Users { Id = "1", Email = "inactive@test.com", Status = UserStatus.InActive };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() =>
                _service.ResetPasswordAsync(loggingProperties, request, CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
            Assert.Equal(AppMessage.UserNotActive, ex.Message);
        }

        [Fact]
        public async Task ResetPasswordAsync_NoActiveOtp_ThrowsAppExceptionUnauthorized()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new ResetPasswordRequestDto { Email = "active@test.com", Password = "newPassword", OtpCode = "123456" };
            var user = new Users { Id = "1", Email = "active@test.com", Status = UserStatus.Active };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _mockUserOtpRepository
                .Setup(r => r.GetActiveOtpByUserIdAsync(loggingProperties, user.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync((UserOtp?)null);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() =>
                _service.ResetPasswordAsync(loggingProperties, request, CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
            Assert.Equal(AppMessage.InvalidOtp, ex.Message);
        }

        [Fact]
        public async Task ResetPasswordAsync_OtpMismatch_IncrementsAttemptsAndThrowsAppException()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new ResetPasswordRequestDto { Email = "mismatch@test.com", Password = "newPassword", OtpCode = "123456" };
            var user = new Users { Id = "1", Email = "mismatch@test.com", Status = UserStatus.Active };
            var userOtp = new UserOtp { Id = "otp123", UserId = user.Id, OtpCode = "654321", Attempts = 1 };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _mockUserOtpRepository
                .Setup(r => r.GetActiveOtpByUserIdAsync(loggingProperties, user.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(userOtp);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() =>
                _service.ResetPasswordAsync(loggingProperties, request, CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
            Assert.Equal(AppMessage.InvalidOtp, ex.Message);

            Assert.Equal(2, userOtp.Attempts);
            _mockUserOtpRepository.Verify(r => r.UpdateAsync(loggingProperties, userOtp, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ResetPasswordAsync_OtpMismatchAttemptsExceeded_DeletesOtpAndThrowsAppException()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new ResetPasswordRequestDto { Email = "limit@test.com", Password = "newPassword", OtpCode = "123456" };
            var user = new Users { Id = "1", Email = "limit@test.com", Status = UserStatus.Active };
            var userOtp = new UserOtp { Id = "otp123", UserId = user.Id, OtpCode = "654321", Attempts = 2 };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _mockUserOtpRepository
                .Setup(r => r.GetActiveOtpByUserIdAsync(loggingProperties, user.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(userOtp);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<AppException>(() =>
                _service.ResetPasswordAsync(loggingProperties, request, CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Unauthorized, ex.StatusCode);
            Assert.Equal(AppMessage.OtpAttemptsExceeded, ex.Message);

            _mockUserOtpRepository.Verify(r => r.DeleteAsync(loggingProperties, userOtp.Id, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ResetPasswordAsync_Success_DeletesOtpResetsLockoutAndUpdatesPassword()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new ResetPasswordRequestDto { Email = "success@test.com", Password = "newPassword", OtpCode = "123456" };
            var user = new Users { Id = "1", Email = "success@test.com", Status = UserStatus.Active, IsLocked = true, NumberOfAttempts = 5 };
            var userOtp = new UserOtp { Id = "otp123", UserId = user.Id, OtpCode = "123456", Attempts = 0 };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _mockUserOtpRepository
                .Setup(r => r.GetActiveOtpByUserIdAsync(loggingProperties, user.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(userOtp);

            // Act
            await _service.ResetPasswordAsync(loggingProperties, request, CancellationToken.None);

            // Assert
            Assert.Equal("newPassword_encrypted", user.Password);
            Assert.False(user.IsLocked);
            Assert.Equal(0, user.NumberOfAttempts);

            _mockUserOtpRepository.Verify(r => r.DeleteAsync(loggingProperties, userOtp.Id, It.IsAny<CancellationToken>()), Times.Once);
            _mockUserRepository.Verify(r => r.UpdateAsync(loggingProperties, user, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task VerifyEmailAsync_AdminUser_ActivatesCompanyAndReturnsAuthResponse()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new VerifyOtpRequestDto { Email = "admin@company.com", OtpCode = "123456" };
            var user = new Users { Id = "u1", Email = "admin@company.com", Role = UserRole.Admin, CompanyId = "c1", Status = UserStatus.Active };
            var company = new Company { Id = "c1", CompanyName = "Test Co", Status = CompanyStatus.IsPending };
            var tokenDto = new TokenDto { Token = "jwt-token", ValidTo = DateTime.UtcNow.AddHours(1) };
            var refreshToken = new RefreshToken { Token = "ref-token" };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _mockCompanyRepository
                .Setup(r => r.GetByIdAsync(loggingProperties, "c1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(company);

            _mockJwtUtils
                .Setup(j => j.GeneratedJwtToken(user))
                .Returns(tokenDto);

            _mockJwtUtils
                .Setup(j => j.GenerateRefreshTokenAsync(It.IsAny<string>(), user, It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(refreshToken);

            // Act
            var result = await _service.VerifyEmailAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(CompanyStatus.IsActive, company.Status);
            _mockCompanyRepository.Verify(r => r.UpdateAsync(loggingProperties, It.Is<Company>(c => c.Id == "c1" && c.Status == CompanyStatus.IsActive), It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
