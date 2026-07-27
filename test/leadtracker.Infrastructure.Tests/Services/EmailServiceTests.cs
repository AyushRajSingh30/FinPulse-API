using leadtracker.Application.DTOs.Common;
using leadtracker.Application.Interfaces.Services;
using leadtracker.Application.Logging;
using leadtracker.Infrastructure.Services;
using Moq;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using ILogger = Serilog.ILogger;
using ILoggerProvider = leadtracker.Application.Interfaces.Services.ILoggerProvider;

namespace leadtracker.Infrastructure.Tests.Services
{
    public class EmailServiceTests
    {
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly EmailService _emailService;

        public EmailServiceTests()
        {
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();

            _mockLoggerProvider
                .Setup(p => p.GetLogger<EmailService>())
                .Returns(_mockLogger.Object);

            _mockLogger
                .Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>()))
                .Returns(_mockLogger.Object);

            _emailService = new EmailService(_mockLoggerProvider.Object);
        }

        [Fact]
        public async Task SendOtpEmailAsync_Successful_LogsAndCompletes()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var email = "test@user.com";
            var otp = "123456";

            // Act
            await _emailService.SendOtpEmailAsync(loggingProperties, email, otp, CancellationToken.None);

            // Assert
            _mockLogger.Verify(
                l => l.Information(It.IsAny<string>(), otp, email),
                Times.Once
            );
        }

        [Fact]
        public async Task SendOtpEmailAsync_ExceptionThrown_LogsErrorAndThrows()
        {
            // Arrange
            var loggingProperties = new LoggingProperties();
            var email = "test@user.com";
            var otp = "123456";

            // Force an exception by throwing from the Information call
            _mockLogger
                .Setup(l => l.Information(It.IsAny<string>(), otp, email))
                .Throws(new Exception("Mail system error"));

            // Act & Assert
            var ex = await Assert.ThrowsAsync<Exception>(() =>
                _emailService.SendOtpEmailAsync(loggingProperties, email, otp, CancellationToken.None));

            Assert.Equal("Mail system error", ex.Message);

            _mockLogger.Verify(
                l => l.Error(It.IsAny<string>(), nameof(_emailService.SendOtpEmailAsync), "Mail system error"),
                Times.Once
            );
        }
    }
}
