using leadtracker.Application.DTOs.Common;
using leadtracker.Application.DTOs.RequestDto;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace leadtracker.Application.Interfaces.Services
{
    public interface IRolePermissionService
    {
        Task<List<string>> GetUserPermissionsAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);
        Task UpdateUserPermissionsAsync(LoggingProperties loggingProperties, UpdateRolePermissionDto dto, AuthUserDto authUser, CancellationToken cancellationToken = default);
    }
}
