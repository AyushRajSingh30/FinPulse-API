using leadtracker.Api.Controllers;
using leadtracker.Application.DTOs.Common;
using leadtracker.Application.DTOs.RequestDto;
using leadtracker.Application.Interfaces.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace leadtracker.Api.Tests.Controller
{
    public class RolePermissionControllerTests
    {
        private readonly Mock<IRolePermissionService> _mockRolePermissionService;
        private readonly RolePermissionController _controller;

        public RolePermissionControllerTests()
        {
            _mockRolePermissionService = new Mock<IRolePermissionService>();
            _controller = new RolePermissionController(_mockRolePermissionService.Object)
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
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, okResult.StatusCode);
        }

        [Fact]
        public async Task UpdateUserPermissions_Authenticated_ReturnsOk()
        {
            // Arrange
            SetupHttpContext("PUT", "/api/v1/RolePermission");
            var dto = new UpdateRolePermissionDto { UserId = "user1", Permissions = new List<string> { "ViewUsers" } };
            _controller.HttpContext.Items["User"] = new AuthUserDto { UserId = "admin1", Role = leadtracker.Domain.Enums.UserRole.SuperAdmin };

            _mockRolePermissionService
                .Setup(s => s.UpdateUserPermissionsAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<AuthUserDto>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.UpdateUserPermissions(dto, CancellationToken.None);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, okResult.StatusCode);
        }
    }
}
