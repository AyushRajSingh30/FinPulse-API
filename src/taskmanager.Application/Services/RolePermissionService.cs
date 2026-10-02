using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Domain.Exceptions;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Entities;
using taskmanager.Domain.Enums;
using System.Diagnostics;

namespace taskmanager.Application.Services
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

    public class RolePermissionService : IRolePermissionService
    {
        private readonly IRolePermissionRepository _rolePermissionRepository;
        private readonly IUserRepository _userRepository;
        private readonly ILogger _logger;

        public RolePermissionService(
            IRolePermissionRepository rolePermissionRepository,
            IUserRepository userRepository,
            ILoggerProvider logger)
        {
            _rolePermissionRepository = rolePermissionRepository;
            _userRepository = userRepository;
            _logger = logger.GetLogger<RolePermissionService>();
        }

        public async Task<List<string>> GetUserPermissionsAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(GetUserPermissionsAsync), watch.ElapsedMilliseconds);

                var rolePermission = await _rolePermissionRepository.GetByUserIdAsync(loggingProperties, userId, cancellationToken);
                if (rolePermission != null && rolePermission.Permissions != null && rolePermission.Permissions.Count > 0)
                {
                    return rolePermission.Permissions;
                }

                // Fallback to role defaults
                var user = await _userRepository.GetByIdAsync(loggingProperties, userId, cancellationToken);
                if (user != null)
                {
                    return RolePermissionDefaults.GetDefaultPermissions(user.Role);
                }

                return new List<string>();
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(GetUserPermissionsAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(GetUserPermissionsAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task UpdateUserPermissionsAsync(LoggingProperties loggingProperties, UpdateRolePermissionDto dto, AuthUserDto authUser, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(UpdateUserPermissionsAsync), watch.ElapsedMilliseconds);

                var targetUser = await _userRepository.GetByIdAsync(loggingProperties, dto.UserId, cancellationToken);
                if (targetUser == null)
                    throw AppException.NotFound(AppMessage.TargetUserNotFound);

                // Authorization Check
                if (authUser.Role != UserRole.SuperAdmin)
                {
                    if (authUser.Role == UserRole.Admin)
                    {
                        var adminUser = await _userRepository.GetByIdAsync(loggingProperties, authUser.UserId, cancellationToken);
                        if (adminUser == null || targetUser.CompanyId != adminUser.CompanyId)
                            throw AppException.Forbidden(AppMessage.RolePermissionOutsideCompanyForbidden);

                        if (targetUser.Role == UserRole.SuperAdmin || targetUser.Role == UserRole.Admin)
                            throw AppException.Forbidden(AppMessage.RolePermissionAdminModifyForbidden);
                    }
                    else
                    {
                        throw AppException.Forbidden(AppMessage.ActionPermissionForbidden);
                    }
                }

                var rolePermission = await _rolePermissionRepository.GetByUserIdAsync(loggingProperties, dto.UserId, cancellationToken);
                if (rolePermission == null)
                {
                    rolePermission = new RolePermission
                    {
                        UserId = dto.UserId,
                        Permissions = dto.Permissions,
                        CreatedBy = authUser.UserId,
                        CreatedOn = DateTime.UtcNow
                    };
                    await _rolePermissionRepository.CreateAsync(loggingProperties, rolePermission, cancellationToken);
                }
                else
                {
                    rolePermission.Permissions = dto.Permissions;
                    rolePermission.ModifiedBy = authUser.UserId;
                    rolePermission.ModifiedOn = DateTime.UtcNow;
                    await _rolePermissionRepository.UpdateAsync(loggingProperties, rolePermission, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(UpdateUserPermissionsAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(UpdateUserPermissionsAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
