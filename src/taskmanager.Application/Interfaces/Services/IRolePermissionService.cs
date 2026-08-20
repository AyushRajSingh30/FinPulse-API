using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace taskmanager.Application.Interfaces.Services
{
    public interface IRolePermissionService
    {
        Task<List<string>> GetUserPermissionsAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);
        Task UpdateUserPermissionsAsync(LoggingProperties loggingProperties, UpdateRolePermissionDto dto, AuthUserDto authUser, CancellationToken cancellationToken = default);
    }
}
