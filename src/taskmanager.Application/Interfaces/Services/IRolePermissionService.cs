using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace taskmanager.Application.Interfaces.Services
{
    /// <summary>
    /// Service interface for managing user role permissions and access control lists.
    /// </summary>
    public interface IRolePermissionService
    {
        /// <summary>
        /// Asynchronously retrieves the list of permissions assigned to a given user.
        /// </summary>
        Task<List<string>> GetUserPermissionsAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously updates permissions for a user, enforcing role and authorization checks.
        /// </summary>
        Task UpdateUserPermissionsAsync(LoggingProperties loggingProperties, UpdateRolePermissionDto dto, AuthUserDto authUser, CancellationToken cancellationToken = default);
    }
}
