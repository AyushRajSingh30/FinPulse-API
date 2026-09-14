using taskmanager.Api.Controllers;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Services;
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
    public class DashboardControllerTests
    {
        private readonly Mock<IDashboardService> _mockDashboardService;
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly DashboardController _controller;

        public DashboardControllerTests()
        {
            _mockDashboardService = new Mock<IDashboardService>();
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();

            _mockLogger
                .Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>()))
                .Returns(_mockLogger.Object);

            _mockLoggerProvider
                .Setup(p => p.GetLogger<DashboardController>())
                .Returns(_mockLogger.Object);

            _controller = new DashboardController(_mockLoggerProvider.Object, _mockDashboardService.Object)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };
        }

        private void SetupHttpContext(string method, string path)
        {
            _controller.HttpContext.Request.Method = method;
            _controller.HttpContext.Request.Path = path;
        }

        [Fact]
        public async Task GetDashboardAnalytics_Success_ReturnsOk()
        {
            // Arrange
            SetupHttpContext("GET", "/api/v1/Dashboard/dashboard-analytics");
            var analytics = new TaskDashboardAnalyticsDto
            {
                TotalTasks = 10,
                CompletedTasksCount = 5,
                PendingTasksCount = 3,
                InProgressTasksCount = 2,
                CompletionRatePercentage = 50
            };

            _mockDashboardService
                .Setup(s => s.GetDashboardAnalyticsAsync(It.IsAny<LoggingProperties>(), It.IsAny<DashboardFilterDto>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(analytics);

            // Act
            var result = await _controller.GetDashboardAnalytics(new DashboardFilterDto { Days = 7 }, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetDashboardAnalytics_AppException_ReturnsBadRequest()
        {
            // Arrange
            SetupHttpContext("GET", "/api/v1/Dashboard/dashboard-analytics");

            _mockDashboardService
                .Setup(s => s.GetDashboardAnalyticsAsync(It.IsAny<LoggingProperties>(), It.IsAny<DashboardFilterDto>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.BadRequest("Analytics failed"));

            // Act
            var result = await _controller.GetDashboardAnalytics(null, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.BadRequest, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetDashboardAnalytics_UnhandledException_Returns500()
        {
            // Arrange
            SetupHttpContext("GET", "/api/v1/Dashboard/dashboard-analytics");

            _mockDashboardService
                .Setup(s => s.GetDashboardAnalyticsAsync(It.IsAny<LoggingProperties>(), It.IsAny<DashboardFilterDto>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Analytics error"));

            // Act
            var result = await _controller.GetDashboardAnalytics(null, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }
    }
}
