using taskmanager.Api.Controllers;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.Interfaces.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using ILogger = Serilog.ILogger;
using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

namespace taskmanager.Api.Tests.Controller
{
    public class RolePermissionControllerTests
    {
        private readonly Mock<IRolePermissionService> _mockRolePermissionService;
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly RolePermissionController _controller;

        public RolePermissionControllerTests()
        {
            _mockRolePermissionService = new Mock<IRolePermissionService>();
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();

            _mockLogger
                .Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>()))
                .Returns(_mockLogger.Object);

            _mockLoggerProvider
                .Setup(p => p.GetLogger<RolePermissionController>())
                .Returns(_mockLogger.Object);

            _controller = new RolePermissionController(_mockLoggerProvider.Object, _mockRolePermissionService.Object)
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
        public async Task GetUserPermissions_Success_ReturnsOk()
        {
            // Arrange
            string userId = "user1";
            SetupHttpContext("GET", $"/api/v1/RolePermission/{userId}");
            var permissions = new List<string> { "ViewUsers" };

            _mockRolePermissionService
                .Setup(s => s.GetUserPermissionsAsync(It.IsAny<LoggingProperties>(), userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(permissions);

            // Act
            var result = await _controller.GetUserPermissions(userId, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }

        [Fact]
        public async Task UpdateUserPermissions_Authenticated_ReturnsOk()
        {
            // Arrange
            SetupHttpContext("PUT", "/api/v1/RolePermission");
            var dto = new UpdateRolePermissionDto { UserId = "user1", Permissions = new List<string> { "ViewUsers" } };
            _controller.HttpContext.Items["User"] = new AuthUserDto { UserId = "admin1", Role = taskmanager.Domain.Enums.UserRole.SuperAdmin };

            _mockRolePermissionService
                .Setup(s => s.UpdateUserPermissionsAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<AuthUserDto>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.UpdateUserPermissions(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }
    }
}
