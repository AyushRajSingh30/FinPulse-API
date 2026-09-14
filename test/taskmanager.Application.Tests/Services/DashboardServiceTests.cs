using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Services;
using Moq;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using ILogger = Serilog.ILogger;
using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

namespace taskmanager.Application.Tests.Services
{
    public class DashboardServiceTests
    {
        private readonly Mock<ITaskService> _mockTaskService;
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly DashboardService _service;
        private readonly LoggingProperties _loggingProperties;

        public DashboardServiceTests()
        {
            _mockTaskService = new Mock<ITaskService>();
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();

            _mockLoggerProvider.Setup(l => l.GetLogger<DashboardService>()).Returns(_mockLogger.Object);
            _mockLogger.Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>())).Returns(_mockLogger.Object);

            _service = new DashboardService(_mockTaskService.Object, _mockLoggerProvider.Object);
            _loggingProperties = new LoggingProperties { UserID = "user123", CompanyId = "company123" };
        }

        [Fact]
        public async Task GetDashboardAnalyticsAsync_Success_CallsTaskServiceAndReturnsAnalytics()
        {
            // Arrange
            var expectedAnalytics = new TaskDashboardAnalyticsDto
            {
                TotalTasks = 20,
                CompletedTasksCount = 12,
                PendingTasksCount = 5,
                InProgressTasksCount = 3,
                CompletionRatePercentage = 60
            };
            var filter = new taskmanager.Application.DTOs.RequestDto.DashboardFilterDto { Days = 30 };

            _mockTaskService
                .Setup(s => s.GetDashboardAnalyticsAsync(_loggingProperties, filter, It.IsAny<CancellationToken>()))
                .ReturnsAsync(expectedAnalytics);

            // Act
            var result = await _service.GetDashboardAnalyticsAsync(_loggingProperties, filter, CancellationToken.None);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(20, result.TotalTasks);
            Assert.Equal(12, result.CompletedTasksCount);
            Assert.Equal(60, result.CompletionRatePercentage);
            _mockTaskService.Verify(s => s.GetDashboardAnalyticsAsync(_loggingProperties, filter, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetDashboardAnalyticsAsync_WhenTaskServiceThrows_PropagatesException()
        {
            // Arrange
            _mockTaskService
                .Setup(s => s.GetDashboardAnalyticsAsync(_loggingProperties, It.IsAny<taskmanager.Application.DTOs.RequestDto.DashboardFilterDto?>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("Task service failure"));

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _service.GetDashboardAnalyticsAsync(_loggingProperties, null, CancellationToken.None));

            Assert.Equal("Task service failure", ex.Message);
            _mockTaskService.Verify(s => s.GetDashboardAnalyticsAsync(_loggingProperties, It.IsAny<taskmanager.Application.DTOs.RequestDto.DashboardFilterDto?>(), It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
