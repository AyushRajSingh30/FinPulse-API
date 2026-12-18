using FinPulse.Api.Authorization.Attributes;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Application.Logging;
using FinPulse.Domain.Common;
using FinPulse.Domain.Enums;
using FinPulse.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Net;
using Asp.Versioning;

namespace FinPulse.Api.Controllers
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = FinPulse.Application.Interfaces.Services.ILoggerProvider;

    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    [ApiController]
    [Authorize]
    public class RolePermissionController : BaseController
    {
        private readonly IRolePermissionService _rolePermissionService;
        private readonly ILogger _logger;

        public RolePermissionController(ILoggerProvider loggerHelper, IRolePermissionService rolePermissionService)
        {
            _rolePermissionService = rolePermissionService;
            _logger = loggerHelper.GetLogger<RolePermissionController>();
        }

        [HttpGet("{userId}")]
        [Authorize(UserRole.SuperAdmin, UserRole.Admin)]
        public async Task<IActionResult> GetUserPermissions(string userId, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { userId }, _logger, nameof(GetUserPermissions), watch);

                var permissions = await _rolePermissionService.GetUserPermissionsAsync(loggingProperties, userId, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Data = permissions;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetUserPermissions), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetUserPermissions), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetUserPermissions), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        [HttpPut]
        [Authorize(UserRole.SuperAdmin, UserRole.Admin)]
        public async Task<IActionResult> UpdateUserPermissions([FromBody] UpdateRolePermissionDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { dto.UserId, dto.Permissions }, _logger, nameof(UpdateUserPermissions), watch);

                var authUser = HttpContext.Items["User"] as AuthUserDto;
                if (authUser == null)
                {
                    throw AppException.Unauthorized(AppMessage.UnauthorizedResponse);
                }

                await _rolePermissionService.UpdateUserPermissionsAsync(loggingProperties, dto, authUser, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.RolePermissionUpdateSuccess;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(UpdateUserPermissions), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(UpdateUserPermissions), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(UpdateUserPermissions), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError });
        }
    }
}
