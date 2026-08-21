using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Exceptions;
using Moq;
using Serilog;
using System;
using System.Diagnostics;
using System.Net;
using Xunit;

namespace taskmanager.Application.Tests.Logging
{
    public class LoggingHelperTests
    {
        private readonly Mock<ILogger> _mockLogger;

        public LoggingHelperTests()
        {
            _mockLogger = new Mock<ILogger>();
            _mockLogger
                .Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>()))
                .Returns(_mockLogger.Object);
        }

        [Fact]
        public void Enrich_ShouldAddPropertiesToLoggerContext()
        {
            // Arrange
            var loggingProperties = new LoggingProperties
            {
                CorrelationId = Guid.NewGuid(),
                HttpMethod = "GET",
                EndPoint = "/api/test"
            };

            // Act
            var result = _mockLogger.Object.Enrich(loggingProperties);

            // Assert
            Assert.NotNull(result);
            _mockLogger.Verify(l => l.ForContext(LogProperties.CorrelationId, loggingProperties.CorrelationId, false), Times.Once);
            _mockLogger.Verify(l => l.ForContext(LogProperties.HttpMethod, loggingProperties.HttpMethod, false), Times.Once);
            _mockLogger.Verify(l => l.ForContext(LogProperties.URI, loggingProperties.EndPoint, false), Times.Once);
        }

        [Fact]
        public void LogRequestReceived_ShouldLogInfoAndDebug()
        {
            // Arrange
            var loggingProperties = new LoggingProperties
            {
                CorrelationId = Guid.NewGuid(),
                HttpMethod = "POST",
                EndPoint = "/api/test"
            };
            var input = new { data = "hello" };
            var watch = Stopwatch.StartNew();

            // Act
            LoggingHelper.LogRequestReceived(loggingProperties, input, _mockLogger.Object, "TestMethod", watch);

            // Assert
            _mockLogger.Verify(l => l.Information(It.IsAny<string>(), loggingProperties.EndPoint, It.IsAny<string>()), Times.Once);
            _mockLogger.Verify(l => l.Debug(It.IsAny<string>(), "TestMethod", It.IsAny<long>()), Times.Once);
        }

        [Fact]
        public void LogResponseSentAndTime_ShouldStopWatchAndLogInfo()
        {
            // Arrange
            var loggingProperties = new LoggingProperties
            {
                CorrelationId = Guid.NewGuid(),
                HttpMethod = "GET",
                EndPoint = "/api/test"
            };
            var watch = Stopwatch.StartNew();

            // Act
            LoggingHelper.LogResponseSentAndTime(loggingProperties, _mockLogger.Object, "TestMethod", watch);

            // Assert
            Assert.False(watch.IsRunning);
            _mockLogger.Verify(l => l.Information(
                It.IsAny<string>(),
                loggingProperties.HttpMethod,
                loggingProperties.EndPoint,
                "TestMethod",
                It.IsAny<long>()), Times.Once);
        }

        [Fact]
        public void HandleException_ShouldSetResponseAndLogError()
        {
            // Arrange
            var ex = new Exception("Critical system failure");
            var response = new ResponseDto();
            var loggingProperties = new LoggingProperties
            {
                CorrelationId = Guid.NewGuid(),
                EndPoint = "/api/test"
            };

            // Act
            LoggingHelper.HandleException(ex, response, loggingProperties, "TestMethod", _mockLogger.Object);

            // Assert
            Assert.True(response.IsError);
            Assert.Equal((int)HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.Equal(AppMessage.ErrorResponse, response.Message);

            _mockLogger.Verify(l => l.ForContext(LogProperties.CorrelationId, loggingProperties.CorrelationId, false), Times.Once);
            _mockLogger.Verify(l => l.ForContext(LogProperties.RequestUri, loggingProperties.EndPoint, false), Times.Once);
            _mockLogger.Verify(l => l.ForContext(LogProperties.ExceptionType, nameof(Exception), false), Times.Once);
            _mockLogger.Verify(l => l.Error(ex, It.IsAny<string>(), "TestMethod", ex.Message), Times.Once);
        }

        [Fact]
        public void HandleBusinessException_ShouldSetResponseAndLogWarning()
        {
            // Arrange
            var ex = new Exception("Invalid business state");
            var response = new ResponseDto();
            var loggingProperties = new LoggingProperties
            {
                CorrelationId = Guid.NewGuid(),
                EndPoint = "/api/test"
            };
            int statusCode = (int)HttpStatusCode.BadRequest;

            // Act
            LoggingHelper.HandleBusinessException(ex, response, statusCode, loggingProperties, "TestMethod", _mockLogger.Object);

            // Assert
            Assert.True(response.IsError);
            Assert.Equal(statusCode, response.StatusCode);
            Assert.Equal(ex.Message, response.Message);

            _mockLogger.Verify(l => l.ForContext(LogProperties.CorrelationId, loggingProperties.CorrelationId, false), Times.Once);
            _mockLogger.Verify(l => l.ForContext(LogProperties.RequestUri, loggingProperties.EndPoint, false), Times.Once);
            _mockLogger.Verify(l => l.ForContext(LogProperties.StatusCode, statusCode, false), Times.Once);
            _mockLogger.Verify(l => l.Warning(ex, It.IsAny<string>(), "TestMethod", statusCode, ex.Message), Times.Once);
        }

        [Fact]
        public void HandleAppException_CodeUnder500_ShouldLogWarning()
        {
            // Arrange
            var ex = AppException.NotFound("Resource not found");
            var response = new ResponseDto();
            var loggingProperties = new LoggingProperties
            {
                CorrelationId = Guid.NewGuid(),
                EndPoint = "/api/test"
            };

            // Act
            LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, "TestMethod", _mockLogger.Object);

            // Assert
            Assert.True(response.IsError);
            Assert.Equal(ex.StatusCode, response.StatusCode);
            Assert.Equal(ex.Message, response.Message);

            _mockLogger.Verify(l => l.ForContext(LogProperties.CorrelationId, loggingProperties.CorrelationId, false), Times.Once);
            _mockLogger.Verify(l => l.ForContext(LogProperties.RequestUri, loggingProperties.EndPoint, false), Times.Once);
            _mockLogger.Verify(l => l.ForContext(LogProperties.StatusCode, ex.StatusCode, false), Times.Once);
            _mockLogger.Verify(l => l.ForContext(LogProperties.ExceptionType, nameof(AppException), false), Times.Once);

            _mockLogger.Verify(l => l.Warning(ex, It.IsAny<string>(), "TestMethod", ex.StatusCode, ex.Message), Times.Once);
            _mockLogger.Verify(l => l.Error(It.IsAny<Exception>(), It.IsAny<string>(), It.IsAny<object[]>()), Times.Never);
        }

        [Fact]
        public void HandleAppException_CodeOverOrEqual500_ShouldLogError()
        {
            // Arrange
            var ex = AppException.InternalServerError("Unexpected system error");
            var response = new ResponseDto();
            var loggingProperties = new LoggingProperties
            {
                CorrelationId = Guid.NewGuid(),
                EndPoint = "/api/test"
            };

            // Act
            LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, "TestMethod", _mockLogger.Object);

            // Assert
            Assert.True(response.IsError);
            Assert.Equal(ex.StatusCode, response.StatusCode);
            Assert.Equal(ex.Message, response.Message);

            _mockLogger.Verify(l => l.ForContext(LogProperties.CorrelationId, loggingProperties.CorrelationId, false), Times.Once);
            _mockLogger.Verify(l => l.ForContext(LogProperties.RequestUri, loggingProperties.EndPoint, false), Times.Once);
            _mockLogger.Verify(l => l.ForContext(LogProperties.StatusCode, ex.StatusCode, false), Times.Once);
            _mockLogger.Verify(l => l.ForContext(LogProperties.ExceptionType, nameof(AppException), false), Times.Once);

            _mockLogger.Verify(l => l.Error(ex, It.IsAny<string>(), "TestMethod", ex.Message), Times.Once);
            _mockLogger.Verify(l => l.Warning(It.IsAny<Exception>(), It.IsAny<string>(), It.IsAny<object[]>()), Times.Never);
        }
    }
}
