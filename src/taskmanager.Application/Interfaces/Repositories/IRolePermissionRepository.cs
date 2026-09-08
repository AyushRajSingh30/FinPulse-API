using taskmanager.Application.DTOs.Common;
using taskmanager.Domain.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace taskmanager.Application.Interfaces.Repositories
{
    /// <summary>
    /// Repository interface for persisting and retrieving user role permissions in the database.
    /// </summary>
    public interface IRolePermissionRepository
    {
        /// <summary>
        /// Asynchronously creates a new role permission mapping in the database.
        /// </summary>
        Task CreateAsync(LoggingProperties loggingProperties, RolePermission rolePermission, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously retrieves role permissions for a specific user ID.
        /// </summary>
        Task<RolePermission?> GetByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously updates an existing role permission mapping in the database.
        /// </summary>
        Task UpdateAsync(LoggingProperties loggingProperties, RolePermission rolePermission, CancellationToken cancellationToken = default);
    }
}
