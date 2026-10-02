using taskmanager.Api.Controllers;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Entities;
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
    public class UserControllerTests
    {
        private readonly Mock<IUserService> _mockUserService;
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly UserController _controller;

        public UserControllerTests()
        {
            _mockUserService = new Mock<IUserService>();
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();

            _mockLogger
                .Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>()))
                .Returns(_mockLogger.Object);

            _mockLoggerProvider
                .Setup(p => p.GetLogger<UserController>())
                .Returns(_mockLogger.Object);

            _controller = new UserController(_mockLoggerProvider.Object, _mockUserService.Object)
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
        public async Task GetUserById_UserExists_ReturnsOkWithUser()
        {
            // Arrange
            string userId = "123";
            SetupHttpContext("GET", $"/api/User/{userId}");
            var user = new Users { Id = userId, FName = "John", LName = "Doe" };

            _mockUserService
                .Setup(s => s.GetUserByIdAsync(It.IsAny<LoggingProperties>(), userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            // Act
            var result = await _controller.GetUserById(userId, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var isErrorProp = value.GetType().GetProperty("isError");
            var dataProp = value.GetType().GetProperty("data");

            Assert.NotNull(messageProp);
            Assert.NotNull(isErrorProp);
            Assert.NotNull(dataProp);

            var message = (string?)messageProp.GetValue(value);
            var isError = (bool?)isErrorProp.GetValue(value);
            var data = (Users?)dataProp.GetValue(value);

            Assert.Equal(AppMessage.UserFetchSuccess, message);
            Assert.False(isError);
            Assert.NotNull(data);
            Assert.Equal(userId, data.Id);
        }

        [Fact]
        public async Task GetUserById_UserDoesNotExist_ReturnsNotFoundError()
        {
            // Arrange
            string userId = "nonexistent";
            SetupHttpContext("GET", $"/api/User/{userId}");

            _mockUserService
                .Setup(s => s.GetUserByIdAsync(It.IsAny<LoggingProperties>(), userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Users?)null);

            // Act
            var result = await _controller.GetUserById(userId, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.NotFound, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var isErrorProp = value.GetType().GetProperty("isError");

            Assert.NotNull(messageProp);
            Assert.NotNull(isErrorProp);

            var message = (string?)messageProp.GetValue(value);
            var isError = (bool?)isErrorProp.GetValue(value);

            Assert.True(isError);
            Assert.Equal(string.Format(AppMessage.UserNotFoundFormat, userId), message);
        }

        [Fact]
        public async Task GetUserDetailedById_UserExists_ReturnsOkWithUserDetailDto()
        {
            // Arrange
            string userId = "12345";
            SetupHttpContext("GET", $"/api/v1/User/detailed/{userId}");
            var userDetail = new UserDetailDto { Id = userId, Name = "John Doe", Email = "john@example.com", Role = UserRole.Admin, Status = UserStatus.Active, CompanyName = "Acme Inc" };

            _mockUserService
                .Setup(s => s.GetUserDetailedByIdAsync(It.IsAny<LoggingProperties>(), userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(userDetail);

            // Act
            var result = await _controller.GetUserDetailedById(userId, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var isErrorProp = value.GetType().GetProperty("isError");
            var dataProp = value.GetType().GetProperty("data");

            Assert.NotNull(messageProp);
            Assert.NotNull(isErrorProp);
            Assert.NotNull(dataProp);

            var message = (string?)messageProp.GetValue(value);
            var isError = (bool?)isErrorProp.GetValue(value);
            var data = (UserDetailDto?)dataProp.GetValue(value);

            Assert.Equal(AppMessage.UserFetchSuccess, message);
            Assert.False(isError);
            Assert.NotNull(data);
            Assert.Equal(userId, data.Id);
            Assert.Equal("John Doe", data.Name);
            Assert.Equal("Acme Inc", data.CompanyName);
        }

        [Fact]
        public async Task GetUserDetailedById_UserDoesNotExist_ReturnsNotFoundError()
        {
            // Arrange
            string userId = "nonexistent";
            SetupHttpContext("GET", $"/api/v1/User/detailed/{userId}");

            _mockUserService
                .Setup(s => s.GetUserDetailedByIdAsync(It.IsAny<LoggingProperties>(), userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((UserDetailDto?)null);

            // Act
            var result = await _controller.GetUserDetailedById(userId, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            var value = objectResult.Value;
            Assert.NotNull(value);

            var isErrorProp = value.GetType().GetProperty("isError");
            Assert.NotNull(isErrorProp);

            var isError = (bool?)isErrorProp.GetValue(value);
            Assert.Equal((int)HttpStatusCode.NotFound, objectResult.StatusCode);
            Assert.True(isError);
        }



        [Fact]
        public async Task UpdateUser_Success_ReturnsOk()
        {
            // Arrange
            string userId = "123";
            SetupHttpContext("PUT", $"/api/User/{userId}");
            var dto = new UserUpdateDto { FName = "John", LName = "Smith", Email = "john.smith@example.com" };
            var updatedUser = new UserDetailDto { Id = userId, FName = "John", LName = "Smith", Email = "john.smith@example.com" };

            _mockUserService
                .Setup(s => s.UpdateUserAsync(It.IsAny<LoggingProperties>(), userId, dto, It.IsAny<CancellationToken>()))
                .ReturnsAsync(updatedUser);

            // Act
            var result = await _controller.UpdateUser(userId, dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var dataProp = value.GetType().GetProperty("data");

            var message = (string?)messageProp?.GetValue(value);
            var data = (UserDetailDto?)dataProp?.GetValue(value);

            Assert.Equal(AppMessage.UserUpdateSuccess, message);
            Assert.NotNull(data);
            Assert.Equal("Smith", data.LName);
        }

        [Fact]
        public async Task UpdateUser_NotFound_ReturnsNotFoundStatus()
        {
            // Arrange
            string userId = "nonexistent";
            SetupHttpContext("PUT", $"/api/User/{userId}");
            var dto = new UserUpdateDto { FName = "John", LName = "Smith", Email = "john.smith@example.com" };

            _mockUserService
                .Setup(s => s.UpdateUserAsync(It.IsAny<LoggingProperties>(), userId, dto, It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.NotFound("User not found"));

            // Act
            var result = await _controller.UpdateUser(userId, dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.NotFound, objectResult.StatusCode);
        }

        [Fact]
        public async Task DeleteUser_Success_ReturnsOk()
        {
            // Arrange
            string userId = "123";
            SetupHttpContext("DELETE", $"/api/User/{userId}");

            _mockUserService
                .Setup(s => s.DeleteUserAsync(It.IsAny<LoggingProperties>(), userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            // Act
            var result = await _controller.DeleteUser(userId, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var message = (string?)messageProp?.GetValue(value);

            Assert.Equal(AppMessage.UserDeleteSuccess, message);
        }

        [Fact]
        public async Task DeleteUser_NotFound_ReturnsNotFoundStatus()
        {
            // Arrange
            string userId = "nonexistent";
            SetupHttpContext("DELETE", $"/api/User/{userId}");

            _mockUserService
                .Setup(s => s.DeleteUserAsync(It.IsAny<LoggingProperties>(), userId, It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.NotFound("User not found"));

            // Act
            var result = await _controller.DeleteUser(userId, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.NotFound, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetUserById_UnhandledException_ReturnsInternalServerError()
        {
            // Arrange
            string userId = "123";
            SetupHttpContext("GET", $"/api/User/{userId}");
            _mockUserService
                .Setup(s => s.GetUserByIdAsync(It.IsAny<LoggingProperties>(), userId, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Database failure"));

            // Act
            var result = await _controller.GetUserById(userId, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }



        [Fact]
        public async Task UpdateUser_UnhandledException_ReturnsInternalServerError()
        {
            // Arrange
            string userId = "123";
            SetupHttpContext("PUT", $"/api/User/{userId}");
            var dto = new UserUpdateDto { FName = "John", LName = "Smith", Email = "john@example.com" };
            _mockUserService
                .Setup(s => s.UpdateUserAsync(It.IsAny<LoggingProperties>(), userId, dto, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Failed to update"));

            // Act
            var result = await _controller.UpdateUser(userId, dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task DeleteUser_UnhandledException_ReturnsInternalServerError()
        {
            // Arrange
            string userId = "123";
            SetupHttpContext("DELETE", $"/api/User/{userId}");
            _mockUserService
                .Setup(s => s.DeleteUserAsync(It.IsAny<LoggingProperties>(), userId, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Failed to delete"));

            // Act
            var result = await _controller.DeleteUser(userId, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetUsers_ValidFilter_ReturnsOkWithUsers()
        {
            // Arrange
            var filter = new UserFilterDto { SearchQuery = "John" };
            SetupHttpContext("GET", "/api/v1/User");
            var users = new List<Users> { new Users { Id = "123", FName = "John", LName = "Doe" } };
            var listResponse = new taskmanager.Application.DTOs.ResponseDto.ListResponseDto
            {
                Items = users,
                TotalCount = 1,
                TotalPages = 1
            };

            _mockUserService
                .Setup(s => s.GetUsersAsync(It.IsAny<LoggingProperties>(), filter, It.IsAny<CancellationToken>()))
                .ReturnsAsync(listResponse);

            // Act
            var result = await _controller.GetUsers(filter, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);

            var value = objectResult.Value;
            Assert.NotNull(value);

            var messageProp = value.GetType().GetProperty("message");
            var isErrorProp = value.GetType().GetProperty("isError");
            var dataProp = value.GetType().GetProperty("data");

            Assert.Equal(AppMessage.UserFetchSuccess, (string?)messageProp?.GetValue(value));
            Assert.False((bool?)isErrorProp?.GetValue(value));
            Assert.Equal(listResponse, (taskmanager.Application.DTOs.ResponseDto.ListResponseDto?)dataProp?.GetValue(value));
        }

        [Fact]
        public async Task InviteUser_Success_ReturnsOk()
        {
            // Arrange
            SetupHttpContext("POST", "/api/v1/User/invite");
            var dto = new InviteUserDto { Email = "test@example.com", Role = UserRole.SaleRep };

            _mockUserService
                .Setup(s => s.InviteUserAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.InviteUser(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }

        [Fact]
        public async Task InviteUser_AppException_ReturnsBadRequest()
        {
            // Arrange
            SetupHttpContext("POST", "/api/v1/User/invite");
            var dto = new InviteUserDto { Email = "existing@example.com", Role = UserRole.SaleRep };

            _mockUserService
                .Setup(s => s.InviteUserAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.BadRequest("User already exists"));

            // Act
            var result = await _controller.InviteUser(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.BadRequest, objectResult.StatusCode);
        }

        [Fact]
        public async Task InviteUser_UnhandledException_ReturnsInternalServerError()
        {
            // Arrange
            SetupHttpContext("POST", "/api/v1/User/invite");
            var dto = new InviteUserDto { Email = "test@example.com", Role = UserRole.SaleRep };

            _mockUserService
                .Setup(s => s.InviteUserAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("SMTP failure"));

            // Act
            var result = await _controller.InviteUser(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task AcceptInvite_Success_ReturnsOk()
        {
            // Arrange
            SetupHttpContext("POST", "/api/v1/User/accept-invite");
            var dto = new AcceptInviteDto { Token = "valid_token", Password = "NewPassword123!" };

            _mockUserService
                .Setup(s => s.AcceptInviteAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await _controller.AcceptInvite(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.OK, objectResult.StatusCode);
        }

        [Fact]
        public async Task AcceptInvite_AppException_ReturnsBadRequest()
        {
            // Arrange
            SetupHttpContext("POST", "/api/v1/User/accept-invite");
            var dto = new AcceptInviteDto { Token = "invalid_token", Password = "NewPassword123!" };

            _mockUserService
                .Setup(s => s.AcceptInviteAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.BadRequest("Invalid token"));

            // Act
            var result = await _controller.AcceptInvite(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.BadRequest, objectResult.StatusCode);
        }

        [Fact]
        public async Task AcceptInvite_UnhandledException_ReturnsInternalServerError()
        {
            // Arrange
            SetupHttpContext("POST", "/api/v1/User/accept-invite");
            var dto = new AcceptInviteDto { Token = "token", Password = "NewPassword123!" };

            _mockUserService
                .Setup(s => s.AcceptInviteAsync(It.IsAny<LoggingProperties>(), dto, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Database error"));

            // Act
            var result = await _controller.AcceptInvite(dto, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetUsers_AppException_ReturnsBadRequest()
        {
            // Arrange
            var filter = new UserFilterDto();
            SetupHttpContext("GET", "/api/v1/User");

            _mockUserService
                .Setup(s => s.GetUsersAsync(It.IsAny<LoggingProperties>(), filter, It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.BadRequest("Invalid filter"));

            // Act
            var result = await _controller.GetUsers(filter, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.BadRequest, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetUsers_UnhandledException_ReturnsInternalServerError()
        {
            // Arrange
            var filter = new UserFilterDto();
            SetupHttpContext("GET", "/api/v1/User");

            _mockUserService
                .Setup(s => s.GetUsersAsync(It.IsAny<LoggingProperties>(), filter, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Unexpected failure"));

            // Act
            var result = await _controller.GetUsers(filter, CancellationToken.None);

            // Assert
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetUserDetailedById_AppException_ReturnsBadRequest()
        {
            string userId = "invalid_id";
            SetupHttpContext("GET", $"/api/v1/User/detailed/{userId}");

            _mockUserService
                .Setup(s => s.GetUserDetailedByIdAsync(It.IsAny<LoggingProperties>(), userId, It.IsAny<CancellationToken>()))
                .ThrowsAsync(AppException.BadRequest("Invalid user ID"));

            var result = await _controller.GetUserDetailedById(userId, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.BadRequest, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetUserDetailedById_UnhandledException_ReturnsInternalServerError()
        {
            string userId = "123";
            SetupHttpContext("GET", $"/api/v1/User/detailed/{userId}");

            _mockUserService
                .Setup(s => s.GetUserDetailedByIdAsync(It.IsAny<LoggingProperties>(), userId, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Database connection failure"));

            var result = await _controller.GetUserDetailedById(userId, CancellationToken.None);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal((int)HttpStatusCode.InternalServerError, objectResult.StatusCode);
        }
    }
}
