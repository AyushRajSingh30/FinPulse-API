using leadtracker.Application.DTOs.Common;
using leadtracker.Domain.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace leadtracker.Application.Interfaces.Repositories
{
    public interface IRolePermissionRepository
    {
        Task CreateAsync(LoggingProperties loggingProperties, RolePermission rolePermission, CancellationToken cancellationToken = default);
        Task<RolePermission?> GetByUserIdAsync(LoggingProperties loggingProperties, string userId, CancellationToken cancellationToken = default);
        Task UpdateAsync(LoggingProperties loggingProperties, RolePermission rolePermission, CancellationToken cancellationToken = default);
    }
}
