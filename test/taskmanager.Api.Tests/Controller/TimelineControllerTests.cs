using taskmanager.Api.Controllers;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Enums;
using taskmanager.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using ILogger = Serilog.ILogger;
using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

namespace taskmanager.Api.Tests.Controller
{
    public class TimelineControllerTests
    {
        private readonly Mock<ITimelineService> _mockTimelineService;
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly TimelineController _controller;

        public TimelineControllerTests()
        {
            _mockTimelineService = new Mock<ITimelineService>();
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();

            _mockLogger
                .Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>()))
                .Returns(_mockLogger.Object);

            _mockLoggerProvider
                .Setup(p => p.GetLogger<TimelineController>())
                .Returns(_mockLogger.Object);

            _controller = new TimelineController(_mockLoggerProvider.Object, _mockTimelineService.Object)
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
        public async Task CreateTimelineEvent_Success_Returns201()
        {
            SetupHttpContext("POST", "/api/v1/timeline");
            var dto = new CreateTimelineEventDto { EntityId = "e1", Title = "Title" };
            var eventResponse = new TimelineResponseDto { Id = "evt1", Title = "Title" };

            _mockTimelineService
                .Setup(s => s.RecordActivityAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(eventResponse);

            var result = await _controller.CreateTimelineEvent(dto, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.Created, objectResult.StatusCode);
        }

        [Fact]
        public async Task CreateTimelineEvent_AppException_ReturnsAppExceptionStatus()
        {
            SetupHttpContext("POST", "/api/v1/timeline");
            var dto = new CreateTimelineEventDto();

            _mockTimelineService
                .Setup(s => s.RecordActivityAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.BadRequest("Invalid payload"));

            var result = await _controller.CreateTimelineEvent(dto, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.BadRequest, objectResult.StatusCode);
        }

        [Fact]
        public async Task CreateTimelineEvent_UnhandledException_Returns500()
        {
            SetupHttpContext("POST", "/api/v1/timeline");
            var dto = new CreateTimelineEventDto();

            _mockTimelineService
                .Setup(s => s.RecordActivityAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Database connection failure"));

            var result = await _controller.CreateTimelineEvent(dto, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetTimeline_Success_Returns200()
        {
            SetupHttpContext("GET", "/api/v1/timeline");
            var filter = new TimelineFilterDto { PageIndex = 1, PageSize = 10 };
            var timelineList = new TimelineListDto
            {
                Items = new List<TimelineResponseDto>(),
                TotalCount = 0
            };

            _mockTimelineService
                .Setup(s => s.GetTimelineAsync(It.IsAny<LoggingProperties>(), filter, It.IsAny<CancellationToken>()))
                .ReturnsAsync(timelineList);

            var result = await _controller.GetTimeline(filter, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetTimeline_AppException_ReturnsErrorStatus()
        {
            SetupHttpContext("GET", "/api/v1/timeline");
            var filter = new TimelineFilterDto();

            _mockTimelineService
                .Setup(s => s.GetTimelineAsync(It.IsAny<LoggingProperties>(), filter, It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.BadRequest("Invalid filter"));

            var result = await _controller.GetTimeline(filter, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.BadRequest, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetTimeline_UnhandledException_Returns500()
        {
            SetupHttpContext("GET", "/api/v1/timeline");
            var filter = new TimelineFilterDto();

            _mockTimelineService
                .Setup(s => s.GetTimelineAsync(It.IsAny<LoggingProperties>(), filter, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Unexpected error"));

            var result = await _controller.GetTimeline(filter, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetById_Success_Returns200()
        {
            SetupHttpContext("GET", "/api/v1/timeline/evt1");
            var timelineEvent = new TimelineResponseDto { Id = "evt1" };

            _mockTimelineService
                .Setup(s => s.GetByIdAsync(It.IsAny<LoggingProperties>(), "evt1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(timelineEvent);

            var result = await _controller.GetById("evt1", CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetById_NotFound_Returns404()
        {
            SetupHttpContext("GET", "/api/v1/timeline/evt99");

            _mockTimelineService
                .Setup(s => s.GetByIdAsync(It.IsAny<LoggingProperties>(), "evt99", It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.NotFound("Event not found"));

            var result = await _controller.GetById("evt99", CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.NotFound, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetById_UnhandledException_Returns500()
        {
            SetupHttpContext("GET", "/api/v1/timeline/evt1");

            _mockTimelineService
                .Setup(s => s.GetByIdAsync(It.IsAny<LoggingProperties>(), "evt1", It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Server failure"));

            var result = await _controller.GetById("evt1", CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetTimelineByEntity_Success_Returns200()
        {
            SetupHttpContext("GET", "/api/v1/timeline/entity/Task/task1");
            var timelineList = new TimelineListDto();

            _mockTimelineService
                .Setup(s => s.GetTimelineByEntityAsync(It.IsAny<LoggingProperties>(), EntityType.Task, "task1", 1, 50, It.IsAny<CancellationToken>()))
                .ReturnsAsync(timelineList);

            var result = await _controller.GetTimelineByEntity(EntityType.Task, "task1", 1, 50, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetTimelineByEntity_AppException_ReturnsErrorStatus()
        {
            SetupHttpContext("GET", "/api/v1/timeline/entity/Task/task1");

            _mockTimelineService
                .Setup(s => s.GetTimelineByEntityAsync(It.IsAny<LoggingProperties>(), EntityType.Task, "task1", 1, 50, It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.BadRequest("Invalid request"));

            var result = await _controller.GetTimelineByEntity(EntityType.Task, "task1", 1, 50, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.BadRequest, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetTimelineByEntity_UnhandledException_Returns500()
        {
            SetupHttpContext("GET", "/api/v1/timeline/entity/Task/task1");

            _mockTimelineService
                .Setup(s => s.GetTimelineByEntityAsync(It.IsAny<LoggingProperties>(), EntityType.Task, "task1", 1, 50, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Unhandled failure"));

            var result = await _controller.GetTimelineByEntity(EntityType.Task, "task1", 1, 50, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetTimelineByUser_Success_Returns200()
        {
            SetupHttpContext("GET", "/api/v1/timeline/user/user1");
            var timelineList = new TimelineListDto();

            _mockTimelineService
                .Setup(s => s.GetTimelineByUserAsync(It.IsAny<LoggingProperties>(), "user1", 1, 50, It.IsAny<CancellationToken>()))
                .ReturnsAsync(timelineList);

            var result = await _controller.GetTimelineByUser("user1", 1, 50, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetTimelineByUser_AppException_ReturnsErrorStatus()
        {
            SetupHttpContext("GET", "/api/v1/timeline/user/user1");

            _mockTimelineService
                .Setup(s => s.GetTimelineByUserAsync(It.IsAny<LoggingProperties>(), "user1", 1, 50, It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.BadRequest("User not found"));

            var result = await _controller.GetTimelineByUser("user1", 1, 50, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.BadRequest, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetTimelineByUser_UnhandledException_Returns500()
        {
            SetupHttpContext("GET", "/api/v1/timeline/user/user1");

            _mockTimelineService
                .Setup(s => s.GetTimelineByUserAsync(It.IsAny<LoggingProperties>(), "user1", 1, 50, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Unhandled failure"));

            var result = await _controller.GetTimelineByUser("user1", 1, 50, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task DeleteTimelineEvent_Success_Returns200()
        {
            SetupHttpContext("DELETE", "/api/v1/timeline/evt1");

            _mockTimelineService
                .Setup(s => s.DeleteTimelineEventAsync(It.IsAny<LoggingProperties>(), "evt1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            var result = await _controller.DeleteTimelineEvent("evt1", CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }

        [Fact]
        public async Task DeleteTimelineEvent_AppException_ReturnsErrorStatus()
        {
            SetupHttpContext("DELETE", "/api/v1/timeline/evt1");

            _mockTimelineService
                .Setup(s => s.DeleteTimelineEventAsync(It.IsAny<LoggingProperties>(), "evt1", It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.NotFound("Event not found"));

            var result = await _controller.DeleteTimelineEvent("evt1", CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.NotFound, objectResult.StatusCode);
        }

        [Fact]
        public async Task DeleteTimelineEvent_UnhandledException_Returns500()
        {
            SetupHttpContext("DELETE", "/api/v1/timeline/evt1");

            _mockTimelineService
                .Setup(s => s.DeleteTimelineEventAsync(It.IsAny<LoggingProperties>(), "evt1", It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Unhandled failure"));

            var result = await _controller.DeleteTimelineEvent("evt1", CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }
    }
}
