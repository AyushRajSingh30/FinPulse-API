using Moq;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Application.Services;
using taskmanager.Domain.Entities;
using taskmanager.Domain.Enums;
using taskmanager.Domain.Exceptions;
using Xunit;
using ILogger = Serilog.ILogger;
using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

namespace taskmanager.Application.Tests.Services
{
    public class RolePermissionServiceTests
    {
        private readonly Mock<IRolePermissionRepository> _mockRolePermissionRepo;
        private readonly Mock<IUserRepository> _mockUserRepo;
        private readonly Mock<ILoggerProvider> _mockLoggerProvider;
        private readonly Mock<ILogger> _mockLogger;
        private readonly RolePermissionService _service;
        private readonly LoggingProperties _loggingProps;

        public RolePermissionServiceTests()
        {
            _mockRolePermissionRepo = new Mock<IRolePermissionRepository>();
            _mockUserRepo = new Mock<IUserRepository>();
            _mockLoggerProvider = new Mock<ILoggerProvider>();
            _mockLogger = new Mock<ILogger>();

            _mockLoggerProvider.Setup(p => p.GetLogger<RolePermissionService>()).Returns(_mockLogger.Object);
            _mockLogger.Setup(l => l.ForContext(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<bool>())).Returns(_mockLogger.Object);

            _service = new RolePermissionService(
                _mockRolePermissionRepo.Object,
                _mockUserRepo.Object,
                _mockLoggerProvider.Object);

            _loggingProps = new LoggingProperties
            {
                CompanyId = "comp-100",
                UserID = "admin-1"
            };
        }

        [Fact]
        public async Task GetUserPermissionsAsync_HasRolePermissions_ReturnsPermissionsList()
        {
            // Arrange
            var rolePermission = new RolePermission
            {
                UserId = "user-1",
                Permissions = new List<string> { "Task.Read", "Task.Write" }
            };

            _mockRolePermissionRepo.Setup(r => r.GetByUserIdAsync(_loggingProps, "user-1", default))
                .ReturnsAsync(rolePermission);

            // Act
            var result = await _service.GetUserPermissionsAsync(_loggingProps, "user-1");

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Count);
            Assert.Contains("Task.Read", result);
        }

        [Fact]
        public async Task GetUserPermissionsAsync_NoRolePermissions_FallsBackToUserRoleDefaults()
        {
            // Arrange
            _mockRolePermissionRepo.Setup(r => r.GetByUserIdAsync(_loggingProps, "user-1", default))
                .ReturnsAsync((RolePermission?)null);

            var user = new Users
            {
                Id = "user-1",
                Role = UserRole.Admin
            };
            _mockUserRepo.Setup(u => u.GetByIdAsync(_loggingProps, "user-1", default))
                .ReturnsAsync(user);

            // Act
            var result = await _service.GetUserPermissionsAsync(_loggingProps, "user-1");

            // Assert
            Assert.NotNull(result);
            Assert.NotEmpty(result);
        }

        [Fact]
        public async Task GetUserPermissionsAsync_UserNotFound_ReturnsEmptyList()
        {
            // Arrange
            _mockRolePermissionRepo.Setup(r => r.GetByUserIdAsync(_loggingProps, "nonexistent", default))
                .ReturnsAsync((RolePermission?)null);
            _mockUserRepo.Setup(u => u.GetByIdAsync(_loggingProps, "nonexistent", default))
                .ReturnsAsync((Users?)null);

            // Act
            var result = await _service.GetUserPermissionsAsync(_loggingProps, "nonexistent");

            // Assert
            Assert.NotNull(result);
            Assert.Empty(result);
        }

        [Fact]
        public async Task UpdateUserPermissionsAsync_TargetUserNotFound_ThrowsNotFound()
        {
            // Arrange
            var dto = new UpdateRolePermissionDto { UserId = "target-user", Permissions = new List<string> { "Task.Read" } };
            var authUser = new AuthUserDto { UserId = "super-1", Role = UserRole.SuperAdmin };

            _mockUserRepo.Setup(u => u.GetByIdAsync(_loggingProps, "target-user", default))
                .ReturnsAsync((Users?)null);

            // Act & Assert
            await Assert.ThrowsAsync<AppException>(() => _service.UpdateUserPermissionsAsync(_loggingProps, dto, authUser));
        }

        [Fact]
        public async Task UpdateUserPermissionsAsync_AdminModifyingOtherCompany_ThrowsForbidden()
        {
            // Arrange
            var dto = new UpdateRolePermissionDto { UserId = "target-user", Permissions = new List<string> { "Task.Read" } };
            var authUser = new AuthUserDto { UserId = "admin-1", Role = UserRole.Admin };

            var targetUser = new Users { Id = "target-user", CompanyId = "comp-A", Role = UserRole.SaleRep };
            var adminUser = new Users { Id = "admin-1", CompanyId = "comp-B", Role = UserRole.Admin };

            _mockUserRepo.Setup(u => u.GetByIdAsync(_loggingProps, "target-user", default))
                .ReturnsAsync(targetUser);
            _mockUserRepo.Setup(u => u.GetByIdAsync(_loggingProps, "admin-1", default))
                .ReturnsAsync(adminUser);

            // Act & Assert
            await Assert.ThrowsAsync<AppException>(() => _service.UpdateUserPermissionsAsync(_loggingProps, dto, authUser));
        }

        [Fact]
        public async Task UpdateUserPermissionsAsync_AdminModifyingAnotherAdmin_ThrowsForbidden()
        {
            // Arrange
            var dto = new UpdateRolePermissionDto { UserId = "target-admin", Permissions = new List<string> { "Task.Read" } };
            var authUser = new AuthUserDto { UserId = "admin-1", Role = UserRole.Admin };

            var targetUser = new Users { Id = "target-admin", CompanyId = "comp-A", Role = UserRole.Admin };
            var adminUser = new Users { Id = "admin-1", CompanyId = "comp-A", Role = UserRole.Admin };

            _mockUserRepo.Setup(u => u.GetByIdAsync(_loggingProps, "target-admin", default))
                .ReturnsAsync(targetUser);
            _mockUserRepo.Setup(u => u.GetByIdAsync(_loggingProps, "admin-1", default))
                .ReturnsAsync(adminUser);

            // Act & Assert
            await Assert.ThrowsAsync<AppException>(() => _service.UpdateUserPermissionsAsync(_loggingProps, dto, authUser));
        }

        [Fact]
        public async Task UpdateUserPermissionsAsync_SuperAdmin_CreatesPermission_Success()
        {
            // Arrange
            var dto = new UpdateRolePermissionDto { UserId = "target-user", Permissions = new List<string> { "Task.Read" } };
            var authUser = new AuthUserDto { UserId = "super-1", Role = UserRole.SuperAdmin };

            var targetUser = new Users { Id = "target-user", CompanyId = "comp-A", Role = UserRole.SaleRep };

            _mockUserRepo.Setup(u => u.GetByIdAsync(_loggingProps, "target-user", default))
                .ReturnsAsync(targetUser);
            _mockRolePermissionRepo.Setup(r => r.GetByUserIdAsync(_loggingProps, "target-user", default))
                .ReturnsAsync((RolePermission?)null);

            // Act
            await _service.UpdateUserPermissionsAsync(_loggingProps, dto, authUser);

            // Assert
            _mockRolePermissionRepo.Verify(r => r.CreateAsync(_loggingProps, It.IsAny<RolePermission>(), default), Times.Once);
        }

        [Fact]
        public async Task UpdateUserPermissionsAsync_SuperAdmin_UpdatesExistingPermission_Success()
        {
            // Arrange
            var dto = new UpdateRolePermissionDto { UserId = "target-user", Permissions = new List<string> { "Task.Read", "Task.Write" } };
            var authUser = new AuthUserDto { UserId = "super-1", Role = UserRole.SuperAdmin };

            var targetUser = new Users { Id = "target-user", CompanyId = "comp-A", Role = UserRole.SaleRep };
            var existingPermission = new RolePermission { UserId = "target-user", Permissions = new List<string> { "Task.Read" } };

            _mockUserRepo.Setup(u => u.GetByIdAsync(_loggingProps, "target-user", default))
                .ReturnsAsync(targetUser);
            _mockRolePermissionRepo.Setup(r => r.GetByUserIdAsync(_loggingProps, "target-user", default))
                .ReturnsAsync(existingPermission);

            // Act
            await _service.UpdateUserPermissionsAsync(_loggingProps, dto, authUser);

            // Assert
            _mockRolePermissionRepo.Verify(r => r.UpdateAsync(_loggingProps, existingPermission, default), Times.Once);
        }
    }
}
