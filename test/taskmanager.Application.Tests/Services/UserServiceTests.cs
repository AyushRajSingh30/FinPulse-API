using AutoMapper;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Application.Services;
using taskmanager.Domain.Common;
using taskmanager.Domain.Entities;
using taskmanager.Domain.Enums;
using taskmanager.Domain.Exceptions;
using taskmanager.Infrastructure.Encryption;
using Microsoft.Extensions.Configuration;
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
    public class UserServiceTests
    {
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly Mock<IUserRepository> _mockUserRepository;
        private readonly Mock<IUserOtpRepository> _mockUserOtpRepository;
        private readonly Mock<IUserInvitedRepository> _mockUserInvitedRepository;
        private readonly Mock<IEmailService> _mockEmailService;
        private readonly Mock<ITimelineService> _mockTimelineService;
        private readonly Mock<IEncryption> _mockEncryption;
        private readonly Mock<IJwtUtils> _mockJwtUtils;
        private readonly Mock<IConfiguration> _mockConfiguration;
        private readonly Mock<IMapper> _mockMapper;
        private readonly UserService _service;

        public UserServiceTests()
        {
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();
            _mockUserRepository = new Mock<IUserRepository>();
            _mockUserOtpRepository = new Mock<IUserOtpRepository>();
            _mockUserInvitedRepository = new Mock<IUserInvitedRepository>();
            _mockEmailService = new Mock<IEmailService>();
            _mockTimelineService = new Mock<ITimelineService>();
            _mockEncryption = new Mock<IEncryption>();
            _mockJwtUtils = new Mock<IJwtUtils>();
            _mockConfiguration = new Mock<IConfiguration>();
            _mockMapper = new Mock<IMapper>();

            _mockMapper.Setup(m => m.Map(It.IsAny<UserUpdateDto>(), It.IsAny<Users>()))
                .Callback((UserUpdateDto dto, Users user) =>
                {
                    if (dto.FName != null) user.FName = dto.FName;
                    if (dto.LName != null) user.LName = dto.LName;
                    if (dto.Email != null) user.Email = dto.Email;
                    if (dto.Role.HasValue) user.Role = dto.Role.Value;
                    if (dto.Status.HasValue) user.Status = dto.Status.Value;
                    if (dto.PhoneCode != null) user.PhoneCode = dto.PhoneCode;
                    if (dto.PhoneNumber != null) user.PhoneNumber = dto.PhoneNumber;
                });

            _mockLogger
                .Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>()))
                .Returns(_mockLogger.Object);

            _mockLoggerProvider
                .Setup(p => p.GetLogger<UserService>())
                .Returns(_mockLogger.Object);

            _mockEncryption
                .Setup(e => e.EncryptString(It.IsAny<string>()))
                .Returns((string s) => s + "_encrypted");

            _service = new UserService(
                _mockUserRepository.Object,
                _mockUserOtpRepository.Object,
                _mockUserInvitedRepository.Object,
                _mockEmailService.Object,
                _mockTimelineService.Object,
                _mockEncryption.Object,
                _mockJwtUtils.Object,
                _mockConfiguration.Object,
                _mockMapper.Object,
                _mockLoggerProvider.Object);
        }

        [Fact]
        public async Task GetUserByIdAsync_UserExists_ReturnsUser()
        {
            // Arrange
            var userId = "12345";
            var expectedUser = new Users { Id = userId, FName = "John", LName = "Doe" };
            var loggingProperties = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "/api/User" };

            _mockUserRepository
                .Setup(r => r.GetByIdAsync(loggingProperties, userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(expectedUser);

            // Act
            var result = await _service.GetUserByIdAsync(loggingProperties, userId, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(userId, result.Id);
            Assert.Equal("John", result.FName);
        }

        [Fact]
        public async Task GetUserByIdAsync_UserDoesNotExist_ReturnsNull()
        {
            // Arrange
            var userId = "nonexistent";
            var loggingProperties = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "/api/User" };

            _mockUserRepository
                .Setup(r => r.GetByIdAsync(loggingProperties, userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Users?)null);

            // Act
            var result = await _service.GetUserByIdAsync(loggingProperties, userId, CancellationToken.None);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task GetUserByIdAsync_ExceptionThrown_LogsAndThrows()
        {
            // Arrange
            var userId = "error-id";
            var loggingProperties = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "/api/User" };
            var exceptionMessage = "Db query failure";

            _mockUserRepository
                .Setup(r => r.GetByIdAsync(loggingProperties, userId, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception(exceptionMessage));

            // Act & Assert
            var exception = await Assert.ThrowsAsync<Exception>(() =>
                _service.GetUserByIdAsync(loggingProperties, userId, CancellationToken.None));

            Assert.Equal(exceptionMessage, exception.Message);
        }

        [Fact]
        public async Task GetUserDetailedByIdAsync_UserExists_ReturnsUserDetailDto()
        {
            // Arrange
            var userId = "12345";
            var expectedDto = new UserDetailDto { Id = userId, Name = "John Doe", Email = "john@example.com", Role = UserRole.Admin, Status = UserStatus.Active, CompanyName = "Acme Inc" };
            var loggingProperties = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "/api/User" };

            _mockUserRepository
                .Setup(r => r.GetUserDetailedByIdAsync(loggingProperties, userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(expectedDto);

            // Act
            var result = await _service.GetUserDetailedByIdAsync(loggingProperties, userId, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(userId, result.Id);
            Assert.Equal("John Doe", result.Name);
            Assert.Equal("Acme Inc", result.CompanyName);
        }

        [Fact]
        public async Task GetUserDetailedByIdAsync_UserDoesNotExist_ReturnsNull()
        {
            // Arrange
            var userId = "nonexistent";
            var loggingProperties = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "/api/User" };

            _mockUserRepository
                .Setup(r => r.GetUserDetailedByIdAsync(loggingProperties, userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((UserDetailDto?)null);

            // Act
            var result = await _service.GetUserDetailedByIdAsync(loggingProperties, userId, CancellationToken.None);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task GetByEmailAsync_Success_ReturnsUser()
        {
            // Arrange
            var loggingProperties = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "/api/User" };
            var email = "alice@example.com";
            var user = new Users { Id = "123", Email = email };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act
            var result = await _service.GetByEmailAsync(loggingProperties, email, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(email, result.Email);
            Assert.Equal("123", result.Id);
            _mockUserRepository.Verify(r => r.GetByEmailAsync(loggingProperties, email, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreateUserAsync_Success_SavesUserToRepository()
        {
            // Arrange
            var loggingProperties = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "/api/User" };
            var user = new Users { FName = "Alice", LName = "Green", Email = "alice@example.com" };

            _mockUserRepository
                .Setup(r => r.CreateAsync(loggingProperties, user, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _service.CreateUserAsync(loggingProperties, user, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Alice", result.FName);
            Assert.Equal("Green", result.LName);
            Assert.Equal("alice@example.com", result.Email);
            _mockUserRepository.Verify(r => r.CreateAsync(loggingProperties, user, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task VerifyEmailAsync_Success_DeletesOtpAndActivatesUser()
        {
            // Arrange
            var loggingProperties = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "/api/User/verify-email" };
            var email = "verify@example.com";
            var request = new VerifyOtpRequestDto { Email = email, OtpCode = "123456" };
            var user = new Users { Id = "user123", Email = email, Status = UserStatus.IsPending };
            var activeOtp = new UserOtp { Id = "otp123", UserId = "user123", OtpCode = "123456", Attempts = 0 };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _mockUserOtpRepository
                .Setup(r => r.GetActiveOtpByUserIdAsync(loggingProperties, user.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(activeOtp);

            _mockUserOtpRepository
                .Setup(r => r.DeleteAsync(loggingProperties, activeOtp.Id, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            _mockUserRepository
                .Setup(r => r.UpdateAsync(loggingProperties, user, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            await _service.VerifyEmailAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None);

            // Assert
            Assert.Equal(UserStatus.Active, user.Status);
            _mockUserOtpRepository.Verify(r => r.DeleteAsync(loggingProperties, activeOtp.Id, It.IsAny<CancellationToken>()), Times.Once);
            _mockUserRepository.Verify(r => r.UpdateAsync(loggingProperties, user, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task VerifyEmailAsync_UserNotFound_ThrowsNotFound()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var request = new VerifyOtpRequestDto { Email = "nonexistent@example.com", OtpCode = "123456" };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, request.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Users?)null);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<AppException>(() =>
                _service.VerifyEmailAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.NotFound, exception.StatusCode);
        }

        [Fact]
        public async Task VerifyEmailAsync_UserAlreadyActive_ThrowsConflict()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var email = "alreadyactive@example.com";
            var request = new VerifyOtpRequestDto { Email = email, OtpCode = "123456" };
            var user = new Users { Id = "user123", Email = email, Status = UserStatus.Active };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<AppException>(() =>
                _service.VerifyEmailAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Conflict, exception.StatusCode);
        }

        [Fact]
        public async Task VerifyEmailAsync_OtpNotFound_ThrowsUnauthorized()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var email = "verify@example.com";
            var request = new VerifyOtpRequestDto { Email = email, OtpCode = "123456" };
            var user = new Users { Id = "user123", Email = email, Status = UserStatus.IsPending };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _mockUserOtpRepository
                .Setup(r => r.GetActiveOtpByUserIdAsync(loggingProperties, user.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync((UserOtp?)null);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<AppException>(() =>
                _service.VerifyEmailAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Unauthorized, exception.StatusCode);
            Assert.Equal(AppMessage.InvalidOtp, exception.Message);
        }

        [Fact]
        public async Task VerifyEmailAsync_OtpCodeMismatch_IncrementsAttempts()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var email = "verify@example.com";
            var request = new VerifyOtpRequestDto { Email = email, OtpCode = "wrong_code" };
            var user = new Users { Id = "user123", Email = email, Status = UserStatus.IsPending };
            var activeOtp = new UserOtp { Id = "otp123", UserId = "user123", OtpCode = "123456", Attempts = 1 };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _mockUserOtpRepository
                .Setup(r => r.GetActiveOtpByUserIdAsync(loggingProperties, user.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(activeOtp);

            _mockUserOtpRepository
                .Setup(r => r.UpdateAsync(loggingProperties, activeOtp, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<AppException>(() =>
                _service.VerifyEmailAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Unauthorized, exception.StatusCode);
            Assert.Equal(AppMessage.InvalidOtp, exception.Message);
            Assert.Equal(2, activeOtp.Attempts);
            _mockUserOtpRepository.Verify(r => r.UpdateAsync(loggingProperties, activeOtp, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task VerifyEmailAsync_OtpAttemptsExceeded_DeletesOtpAndThrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var email = "verify@example.com";
            var request = new VerifyOtpRequestDto { Email = email, OtpCode = "wrong_code" };
            var user = new Users { Id = "user123", Email = email, Status = UserStatus.IsPending };
            var activeOtp = new UserOtp { Id = "otp123", UserId = "user123", OtpCode = "123456", Attempts = 2 };

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _mockUserOtpRepository
                .Setup(r => r.GetActiveOtpByUserIdAsync(loggingProperties, user.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(activeOtp);

            _mockUserOtpRepository
                .Setup(r => r.DeleteAsync(loggingProperties, activeOtp.Id, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<AppException>(() =>
                _service.VerifyEmailAsync(loggingProperties, request, "127.0.0.1", CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Unauthorized, exception.StatusCode);
            Assert.Equal(AppMessage.OtpAttemptsExceeded, exception.Message);
            _mockUserOtpRepository.Verify(r => r.DeleteAsync(loggingProperties, activeOtp.Id, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UpdateUserAsync_Success_ReturnsUpdatedUser()
        {
            // Arrange
            var loggingProperties = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "/api/User" };
            var userId = "111";
            var dto = new UserUpdateDto { FName = "Bob", LName = "Brown", Email = "bob.brown@example.com" };
            var existingUser = new Users { Id = userId, FName = "Bob", LName = "Old", Email = "bob.old@example.com" };

            _mockUserRepository
                .Setup(r => r.GetByIdAsync(loggingProperties, userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingUser);

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, dto.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Users?)null);

            _mockUserRepository
                .Setup(r => r.UpdateAsync(loggingProperties, It.IsAny<Users>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _service.UpdateUserAsync(loggingProperties, userId, dto, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Bob", result.FName);
            Assert.Equal("Brown", result.LName);
            Assert.Equal("bob.brown@example.com", result.Email);
            _mockUserRepository.Verify(r => r.UpdateAsync(loggingProperties, It.IsAny<Users>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UpdateUserAsync_EmailConflict_ThrowsAppExceptionConflict()
        {
            // Arrange
            var loggingProperties = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "/api/User" };
            var userId = "111";
            var dto = new UserUpdateDto { FName = "Bob", LName = "Brown", Email = "conflict@example.com" };
            var existingUser = new Users { Id = userId, FName = "Bob", Email = "bob.old@example.com" };
            var conflictUser = new Users { Id = "222", Email = "conflict@example.com" };

            _mockUserRepository
                .Setup(r => r.GetByIdAsync(loggingProperties, userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingUser);

            _mockUserRepository
                .Setup(r => r.GetByEmailAsync(loggingProperties, dto.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(conflictUser);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<AppException>(() =>
                _service.UpdateUserAsync(loggingProperties, userId, dto, CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.Conflict, exception.StatusCode);
            Assert.Equal(string.Format(AppMessage.UserEmailConflictFormat, dto.Email), exception.Message);
        }

        [Fact]
        public async Task UpdateUserAsync_UserNotFound_ThrowsAppExceptionNotFound()
        {
            // Arrange
            var loggingProperties = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "/api/User" };
            var userId = "nonexistent";
            var dto = new UserUpdateDto { FName = "Bob", LName = "Brown", Email = "bob@example.com" };

            _mockUserRepository
                .Setup(r => r.GetByIdAsync(loggingProperties, userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Users?)null);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<AppException>(() =>
                _service.UpdateUserAsync(loggingProperties, userId, dto, CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.NotFound, exception.StatusCode);
            Assert.Equal(string.Format(AppMessage.UserNotFoundFormat, userId), exception.Message);
        }

        [Fact]
        public async Task DeleteUserAsync_Success_ReturnsTrue()
        {
            // Arrange
            var loggingProperties = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "/api/User" };
            var userId = "111";

            _mockUserRepository
                .Setup(r => r.DeleteAsync(loggingProperties, userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            // Act
            var result = await _service.DeleteUserAsync(loggingProperties, userId, CancellationToken.None);

            // Assert
            Assert.True(result);
            _mockUserRepository.Verify(r => r.DeleteAsync(loggingProperties, userId, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task DeleteUserAsync_UserNotFound_ThrowsAppExceptionNotFound()
        {
            // Arrange
            var loggingProperties = new LoggingProperties { CorrelationId = Guid.NewGuid(), EndPoint = "/api/User" };
            var userId = "nonexistent";

            _mockUserRepository
                .Setup(r => r.DeleteAsync(loggingProperties, userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<AppException>(() =>
                _service.DeleteUserAsync(loggingProperties, userId, CancellationToken.None));

            Assert.Equal((int)HttpStatusCode.NotFound, exception.StatusCode);
            Assert.Equal(string.Format(AppMessage.UserNotFoundFormat, userId), exception.Message);
        }

        [Fact]
        public async Task GetUsersAsync_ValidFilter_ReturnsListResponseDto()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var filter = new UserFilterDto { SearchQuery = "John", PageNumber = 1, PageSize = 10 };
            var users = new List<UserListDto> { new UserListDto { Id = "123", Name = "John Doe" } };

            _mockUserRepository
                .Setup(r => r.GetUsersAsync(loggingProperties, filter, It.IsAny<CancellationToken>()))
                .ReturnsAsync((users, 1L));

            // Act
            var result = await _service.GetUsersAsync(loggingProperties, filter, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(1, result.TotalCount);
            Assert.Equal(1, result.TotalPages);
            Assert.NotNull(result.Items);
            var itemsList = System.Linq.Enumerable.ToList(result.Items.Cast<UserListDto>());
            Assert.Single(itemsList);
            Assert.Equal("John Doe", itemsList[0].Name);
        }
    }
}
