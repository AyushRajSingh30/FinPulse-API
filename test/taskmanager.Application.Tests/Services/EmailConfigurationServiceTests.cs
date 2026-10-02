using Moq;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Application.Services;
using taskmanager.Domain.Entities;
using taskmanager.Domain.Exceptions;
using Xunit;
using ILogger = Serilog.ILogger;
using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

namespace taskmanager.Application.Tests.Services
{
    public class EmailConfigurationServiceTests
    {
        private readonly Mock<IEmailConfigurationRepository> _mockRepo;
        private readonly Mock<IEncryption> _mockEncryption;
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly EmailConfigurationService _service;
        private readonly LoggingProperties _loggingProps;

        public EmailConfigurationServiceTests()
        {
            _mockRepo = new Mock<IEmailConfigurationRepository>();
            _mockEncryption = new Mock<IEncryption>();
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();

            _mockLoggerProvider.Setup(p => p.GetLogger<EmailConfigurationService>()).Returns(_mockLogger.Object);
            _mockLogger.Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>())).Returns(_mockLogger.Object);

            _service = new EmailConfigurationService(
                _mockRepo.Object,
                _mockEncryption.Object,
                _mockLoggerProvider.Object);

            _loggingProps = new LoggingProperties
            {
                CompanyId = "comp-123",
                UserID = "user-456"
            };
        }

        [Fact]
        public async Task SaveConfigurationAsync_NewConfig_WithPassword_CreatesConfig()
        {
            // Arrange
            var dto = new EmailConfigurationDto
            {
                Host = "smtp.example.com",
                Port = 587,
                Username = "user@example.com",
                Password = "SecretPassword123",
                FromEmail = "no-reply@example.com",
                FromName = "Example App",
                EnableSsl = true,
                IsEnabled = true
            };

            _mockRepo.Setup(r => r.GetByCompanyIdAsync(_loggingProps, "comp-123", default))
                .ReturnsAsync((EmailConfiguration?)null);
            _mockEncryption.Setup(e => e.EncryptString("SecretPassword123"))
                .Returns("encrypted_secret");

            // Act
            var result = await _service.SaveConfigurationAsync(_loggingProps, dto);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("comp-123", result.CompanyId);
            Assert.Equal("smtp.example.com", result.Host);
            Assert.True(result.HasPassword);
            _mockRepo.Verify(r => r.CreateAsync(_loggingProps, It.IsAny<EmailConfiguration>(), default), Times.Once);
        }

        [Fact]
        public async Task SaveConfigurationAsync_ExistingConfig_UpdatesConfig()
        {
            // Arrange
            var existing = new EmailConfiguration
            {
                Id = "config-99",
                CompanyId = "comp-123",
                Host = "old.example.com",
                Password = "existing_encrypted_pass"
            };

            var dto = new EmailConfigurationDto
            {
                Host = "new.example.com",
                Port = 465,
                Username = "new@example.com",
                Password = "", // Empty password means keep existing
                FromEmail = "new@example.com",
                IsEnabled = true
            };

            _mockRepo.Setup(r => r.GetByCompanyIdAsync(_loggingProps, "comp-123", default))
                .ReturnsAsync(existing);

            // Act
            var result = await _service.SaveConfigurationAsync(_loggingProps, dto);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("new.example.com", result.Host);
            _mockRepo.Verify(r => r.UpdateAsync(_loggingProps, existing, default), Times.Once);
        }

        [Fact]
        public async Task SaveConfigurationAsync_NoPassword_ThrowsAppExceptionBadRequest()
        {
            // Arrange
            var dto = new EmailConfigurationDto
            {
                Host = "smtp.example.com",
                Port = 587,
                Username = "user@example.com",
                Password = "",
                FromEmail = "no-reply@example.com"
            };

            _mockRepo.Setup(r => r.GetByCompanyIdAsync(_loggingProps, "comp-123", default))
                .ReturnsAsync((EmailConfiguration?)null);

            // Act & Assert
            await Assert.ThrowsAsync<AppException>(() => _service.SaveConfigurationAsync(_loggingProps, dto));
        }

        [Fact]
        public async Task GetConfigurationAsync_ConfigExists_ReturnsDto()
        {
            // Arrange
            var config = new EmailConfiguration
            {
                Id = "config-1",
                CompanyId = "comp-123",
                Host = "smtp.example.com",
                Port = 587,
                Username = "test@example.com",
                FromEmail = "test@example.com",
                Password = "enc"
            };

            _mockRepo.Setup(r => r.GetByCompanyIdAsync(_loggingProps, "comp-123", default))
                .ReturnsAsync(config);

            // Act
            var result = await _service.GetConfigurationAsync(_loggingProps);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("config-1", result.Id);
            Assert.False(result.IsSuperAdminFallback);
        }

        [Fact]
        public async Task GetConfigurationAsync_CompanyConfigNull_FallsBackToSuperAdmin()
        {
            // Arrange
            var superAdminConfig = new EmailConfiguration
            {
                Id = "config-super",
                CompanyId = "super-admin",
                Host = "global.example.com"
            };

            _mockRepo.Setup(r => r.GetByCompanyIdAsync(_loggingProps, "comp-123", default))
                .ReturnsAsync((EmailConfiguration?)null);
            _mockRepo.Setup(r => r.GetGlobalOrSuperAdminConfigAsync(_loggingProps, default))
                .ReturnsAsync(superAdminConfig);

            // Act
            var result = await _service.GetConfigurationAsync(_loggingProps);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("config-super", result.Id);
            Assert.True(result.IsSuperAdminFallback);
        }

        [Fact]
        public async Task GetConfigurationAsync_NoConfigAtAll_ReturnsNull()
        {
            // Arrange
            _mockRepo.Setup(r => r.GetByCompanyIdAsync(_loggingProps, "comp-123", default))
                .ReturnsAsync((EmailConfiguration?)null);
            _mockRepo.Setup(r => r.GetGlobalOrSuperAdminConfigAsync(_loggingProps, default))
                .ReturnsAsync((EmailConfiguration?)null);

            // Act
            var result = await _service.GetConfigurationAsync(_loggingProps);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task DeleteConfigurationAsync_ConfigExists_DeletesSuccessfully()
        {
            // Arrange
            var config = new EmailConfiguration { Id = "cfg-1", CompanyId = "comp-123" };
            _mockRepo.Setup(r => r.GetByCompanyIdAsync(_loggingProps, "comp-123", default))
                .ReturnsAsync(config);
            _mockRepo.Setup(r => r.DeleteAsync(_loggingProps, "cfg-1", default))
                .ReturnsAsync(true);

            // Act
            var result = await _service.DeleteConfigurationAsync(_loggingProps, "comp-123");

            // Assert
            Assert.True(result);
        }

        [Fact]
        public async Task DeleteConfigurationAsync_ConfigNotFound_ThrowsNotFoundException()
        {
            // Arrange
            _mockRepo.Setup(r => r.GetByCompanyIdAsync(_loggingProps, "comp-123", default))
                .ReturnsAsync((EmailConfiguration?)null);

            // Act & Assert
            await Assert.ThrowsAsync<AppException>(() => _service.DeleteConfigurationAsync(_loggingProps, "comp-123"));
        }
    }
}
