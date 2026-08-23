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
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using ILogger = Serilog.ILogger;
using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;
using TaskStatus = taskmanager.Domain.Enums.TaskStatus;

namespace taskmanager.Api.Tests.Controller
{
    public class TaskControllerTests
    {
        private readonly Mock<ITaskService> _mockTaskService;
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly TaskController _controller;

        public TaskControllerTests()
        {
            _mockTaskService = new Mock<ITaskService>();
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();

            _mockLogger
                .Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>()))
                .Returns(_mockLogger.Object);

            _mockLoggerProvider
                .Setup(p => p.GetLogger<TaskController>())
                .Returns(_mockLogger.Object);

            _controller = new TaskController(_mockLoggerProvider.Object, _mockTaskService.Object)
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
        public async Task CreateTask_Success_ReturnsCreated()
        {
            // Arrange
            SetupHttpContext("POST", "/api/v1/Task");
            var dto = new CreateTaskDto { Title = "Test Task" };
            var taskDto = new TaskResponseDto { Id = "123", Title = "Test Task" };

            _mockTaskService
                .Setup(s => s.CreateTaskAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(taskDto);

            // Act
            var result = await _controller.CreateTask(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.Created, objectResult.StatusCode);
        }

        [Fact]
        public async Task CreateTask_AppException_ReturnsBadRequest()
        {
            // Arrange
            SetupHttpContext("POST", "/api/v1/Task");
            var dto = new CreateTaskDto { Title = "Test Task" };

            _mockTaskService
                .Setup(s => s.CreateTaskAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.BadRequest("Invalid title"));

            // Act
            var result = await _controller.CreateTask(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.BadRequest, objectResult.StatusCode);
        }

        [Fact]
        public async Task CreateTask_UnhandledException_ReturnsInternalServerError()
        {
            // Arrange
            SetupHttpContext("POST", "/api/v1/Task");
            var dto = new CreateTaskDto { Title = "Test Task" };

            _mockTaskService
                .Setup(s => s.CreateTaskAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Database error"));

            // Act
            var result = await _controller.CreateTask(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetTaskById_Success_ReturnsOk()
        {
            // Arrange
            string id = "123";
            SetupHttpContext("GET", $"/api/v1/Task/{id}");
            var taskDto = new TaskResponseDto { Id = id, Title = "Test Task" };

            _mockTaskService
                .Setup(s => s.GetTaskByIdAsync(It.IsAny<LoggingProperties>(), id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(taskDto);

            // Act
            var result = await _controller.GetTaskById(id, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetTaskById_NotFound_ReturnsNotFoundStatus()
        {
            // Arrange
            string id = "999";
            SetupHttpContext("GET", $"/api/v1/Task/{id}");

            _mockTaskService
                .Setup(s => s.GetTaskByIdAsync(It.IsAny<LoggingProperties>(), id, It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.NotFound("Task not found"));

            // Act
            var result = await _controller.GetTaskById(id, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.NotFound, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetTasks_Success_ReturnsOk()
        {
            // Arrange
            var filter = new TaskFilterDto();
            SetupHttpContext("GET", "/api/v1/Task");
            var listResponse = new ListResponseDto { Items = new List<TaskListDto>(), TotalCount = 0 };

            _mockTaskService
                .Setup(s => s.GetTasksAsync(It.IsAny<LoggingProperties>(), filter, It.IsAny<CancellationToken>()))
                .ReturnsAsync(listResponse);

            // Act
            var result = await _controller.GetTasks(filter, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetDashboardAnalytics_Success_ReturnsOk()
        {
            // Arrange
            SetupHttpContext("GET", "/api/v1/Task/dashboard-analytics");
            var analytics = new TaskDashboardAnalyticsDto();

            _mockTaskService
                .Setup(s => s.GetDashboardAnalyticsAsync(It.IsAny<LoggingProperties>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(analytics);

            // Act
            var result = await _controller.GetDashboardAnalytics(CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }

        [Fact]
        public async Task UpdateTask_Success_ReturnsOk()
        {
            // Arrange
            string id = "123";
            SetupHttpContext("PUT", $"/api/v1/Task/{id}");
            var dto = new UpdateTaskDto { Title = "Updated Task" };
            var taskDto = new TaskResponseDto { Id = id, Title = "Updated Task" };

            _mockTaskService
                .Setup(s => s.UpdateTaskAsync(It.IsAny<LoggingProperties>(), id, dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(taskDto);

            // Act
            var result = await _controller.UpdateTask(id, dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }

        [Fact]
        public async Task UpdateTaskStatus_Success_ReturnsOk()
        {
            // Arrange
            string id = "123";
            SetupHttpContext("PATCH", $"/api/v1/Task/{id}/status");

            _mockTaskService
                .Setup(s => s.UpdateTaskStatusAsync(It.IsAny<LoggingProperties>(), id, TaskStatus.Completed, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TaskResponseDto { Id = id, Status = TaskStatus.Completed });

            // Act
            var result = await _controller.UpdateTaskStatus(id, TaskStatus.Completed, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }

        [Fact]
        public async Task TogglePin_Success_ReturnsOk()
        {
            // Arrange
            string id = "123";
            SetupHttpContext("PATCH", $"/api/v1/Task/{id}/pin");

            _mockTaskService
                .Setup(s => s.TogglePinAsync(It.IsAny<LoggingProperties>(), id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TaskResponseDto { Id = id, IsPinned = true });

            // Act
            var result = await _controller.TogglePin(id, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }

        [Fact]
        public async Task DeleteTask_Success_ReturnsOk()
        {
            // Arrange
            string id = "123";
            SetupHttpContext("DELETE", $"/api/v1/Task/{id}");

            _mockTaskService
                .Setup(s => s.DeleteTaskAsync(It.IsAny<LoggingProperties>(), id, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.DeleteTask(id, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetTaskById_UnhandledException_Returns500()
        {
            string id = "123";
            SetupHttpContext("GET", $"/api/v1/Task/{id}");

            _mockTaskService
                .Setup(s => s.GetTaskByIdAsync(It.IsAny<LoggingProperties>(), id, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("System error"));

            var result = await _controller.GetTaskById(id, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetTasks_AppException_ReturnsBadRequest()
        {
            var filter = new TaskFilterDto();
            SetupHttpContext("GET", "/api/v1/Task");

            _mockTaskService
                .Setup(s => s.GetTasksAsync(It.IsAny<LoggingProperties>(), filter, It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.BadRequest("Invalid filter"));

            var result = await _controller.GetTasks(filter, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.BadRequest, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetTasks_UnhandledException_Returns500()
        {
            var filter = new TaskFilterDto();
            SetupHttpContext("GET", "/api/v1/Task");

            _mockTaskService
                .Setup(s => s.GetTasksAsync(It.IsAny<LoggingProperties>(), filter, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("System error"));

            var result = await _controller.GetTasks(filter, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetDashboardAnalytics_AppException_ReturnsBadRequest()
        {
            SetupHttpContext("GET", "/api/v1/Task/dashboard-analytics");

            _mockTaskService
                .Setup(s => s.GetDashboardAnalyticsAsync(It.IsAny<LoggingProperties>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.BadRequest("Analytics failed"));

            var result = await _controller.GetDashboardAnalytics(CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.BadRequest, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetDashboardAnalytics_UnhandledException_Returns500()
        {
            SetupHttpContext("GET", "/api/v1/Task/dashboard-analytics");

            _mockTaskService
                .Setup(s => s.GetDashboardAnalyticsAsync(It.IsAny<LoggingProperties>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Analytics error"));

            var result = await _controller.GetDashboardAnalytics(CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task UpdateTask_AppException_ReturnsBadRequest()
        {
            string id = "123";
            SetupHttpContext("PUT", $"/api/v1/Task/{id}");
            var dto = new UpdateTaskDto { Title = "Updated Task" };

            _mockTaskService
                .Setup(s => s.UpdateTaskAsync(It.IsAny<LoggingProperties>(), id, dto, It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.BadRequest("Invalid payload"));

            var result = await _controller.UpdateTask(id, dto, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.BadRequest, objectResult.StatusCode);
        }

        [Fact]
        public async Task UpdateTask_UnhandledException_Returns500()
        {
            string id = "123";
            SetupHttpContext("PUT", $"/api/v1/Task/{id}");
            var dto = new UpdateTaskDto { Title = "Updated Task" };

            _mockTaskService
                .Setup(s => s.UpdateTaskAsync(It.IsAny<LoggingProperties>(), id, dto, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("System error"));

            var result = await _controller.UpdateTask(id, dto, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task UpdateTaskStatus_AppException_ReturnsBadRequest()
        {
            string id = "123";
            SetupHttpContext("PATCH", $"/api/v1/Task/{id}/status");

            _mockTaskService
                .Setup(s => s.UpdateTaskStatusAsync(It.IsAny<LoggingProperties>(), id, TaskStatus.Completed, It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.BadRequest("Invalid transition"));

            var result = await _controller.UpdateTaskStatus(id, TaskStatus.Completed, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.BadRequest, objectResult.StatusCode);
        }

        [Fact]
        public async Task UpdateTaskStatus_UnhandledException_Returns500()
        {
            string id = "123";
            SetupHttpContext("PATCH", $"/api/v1/Task/{id}/status");

            _mockTaskService
                .Setup(s => s.UpdateTaskStatusAsync(It.IsAny<LoggingProperties>(), id, TaskStatus.Completed, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("System error"));

            var result = await _controller.UpdateTaskStatus(id, TaskStatus.Completed, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task TogglePin_AppException_ReturnsBadRequest()
        {
            string id = "123";
            SetupHttpContext("PATCH", $"/api/v1/Task/{id}/pin");

            _mockTaskService
                .Setup(s => s.TogglePinAsync(It.IsAny<LoggingProperties>(), id, It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.BadRequest("Toggle failed"));

            var result = await _controller.TogglePin(id, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.BadRequest, objectResult.StatusCode);
        }

        [Fact]
        public async Task TogglePin_UnhandledException_Returns500()
        {
            string id = "123";
            SetupHttpContext("PATCH", $"/api/v1/Task/{id}/pin");

            _mockTaskService
                .Setup(s => s.TogglePinAsync(It.IsAny<LoggingProperties>(), id, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("System error"));

            var result = await _controller.TogglePin(id, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task DeleteTask_AppException_ReturnsNotFound()
        {
            string id = "123";
            SetupHttpContext("DELETE", $"/api/v1/Task/{id}");

            _mockTaskService
                .Setup(s => s.DeleteTaskAsync(It.IsAny<LoggingProperties>(), id, It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.NotFound("Task not found"));

            var result = await _controller.DeleteTask(id, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.NotFound, objectResult.StatusCode);
        }

        [Fact]
        public async Task DeleteTask_UnhandledException_Returns500()
        {
            string id = "123";
            SetupHttpContext("DELETE", $"/api/v1/Task/{id}");

            _mockTaskService
                .Setup(s => s.DeleteTaskAsync(It.IsAny<LoggingProperties>(), id, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("System error"));

            var result = await _controller.DeleteTask(id, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }
    }
}
