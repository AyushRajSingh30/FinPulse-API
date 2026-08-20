using taskmanager.Api.Authorization.Attributes;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Domain.Common;
using taskmanager.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Asp.Versioning;

namespace taskmanager.Api.Controllers
{
    using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    [ApiController]
    [Authorize]
    public class RolePermissionController : BaseController
    {
        private readonly IRolePermissionService _rolePermissionService;

        public RolePermissionController(IRolePermissionService rolePermissionService)
        {
            _rolePermissionService = rolePermissionService;
        }

        [HttpGet("{userId}")]
        [Authorize(UserRole.SuperAdmin, UserRole.Admin)]
        public async Task<IActionResult> GetUserPermissions(string userId, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();

            try
            {
                var permissions = await _rolePermissionService.GetUserPermissionsAsync(loggingProperties, userId, cancellationToken);
                return Ok(new taskmanager.Application.DTOs.ResponseDto.ResponseDto { StatusCode = (int)System.Net.HttpStatusCode.OK, Data = permissions });
            }
            finally
            {
                watch.Stop();
            }
        }

        [HttpPut]
        [Authorize(UserRole.SuperAdmin, UserRole.Admin)]
        public async Task<IActionResult> UpdateUserPermissions([FromBody] UpdateRolePermissionDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var authUser = HttpContext.Items["User"] as AuthUserDto;

            try
            {
                if (authUser != null)
                {
                    await _rolePermissionService.UpdateUserPermissionsAsync(loggingProperties, dto, authUser, cancellationToken);
                }
                return Ok(new taskmanager.Application.DTOs.ResponseDto.ResponseDto { StatusCode = (int)System.Net.HttpStatusCode.OK, Message = "User permissions updated successfully." });
            }
            finally
            {
                watch.Stop();
            }
        }
    }
}
