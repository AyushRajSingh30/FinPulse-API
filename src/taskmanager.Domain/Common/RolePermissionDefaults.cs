using taskmanager.Domain.Enums;
using System.Collections.Generic;

namespace taskmanager.Domain.Common
{
    public static class RolePermissionDefaults
    {
        public static readonly Dictionary<UserRole, List<string>> Defaults = new()
        {
            {
                UserRole.SuperAdmin,
                new List<string>
                {
                    AppPermissions.ViewUsers,
                    AppPermissions.CreateUser,
                    AppPermissions.EditUser,
                    AppPermissions.DeleteUser,
                    AppPermissions.ManageRoles,
                    AppPermissions.ViewCompany,
                    AppPermissions.ManageCompany,
                    AppPermissions.ViewTenantManagement,
                    AppPermissions.ManageTenants,
                    AppPermissions.ViewTasks,
                    AppPermissions.CreateTask,
                    AppPermissions.EditTask,
                    AppPermissions.DeleteTask,
                    AppPermissions.ViewLabels,
                    AppPermissions.CreateLabel,
                    AppPermissions.EditLabel,
                    AppPermissions.DeleteLabel,
                    AppPermissions.ViewTimeline,
                    AppPermissions.ViewEmailConfig,
                    AppPermissions.ManageEmailConfig
                }
            },
            {
                UserRole.Admin,
                new List<string>
                {
                    AppPermissions.ViewUsers,
                    AppPermissions.CreateUser,
                    AppPermissions.EditUser,
                    AppPermissions.DeleteUser,
                    AppPermissions.ManageRoles,
                    AppPermissions.ViewCompany,
                    AppPermissions.ManageCompany,
                    AppPermissions.ViewTasks,
                    AppPermissions.CreateTask,
                    AppPermissions.EditTask,
                    AppPermissions.DeleteTask,
                    AppPermissions.ViewLabels,
                    AppPermissions.CreateLabel,
                    AppPermissions.EditLabel,
                    AppPermissions.DeleteLabel,
                    AppPermissions.ViewTimeline,
                    AppPermissions.ViewEmailConfig,
                    AppPermissions.ManageEmailConfig
                }
            },
            {
                UserRole.SaleRep,
                new List<string>
                {
                    AppPermissions.ViewTasks,
                    AppPermissions.CreateTask,
                    AppPermissions.EditTask,
                    AppPermissions.DeleteTask,
                    AppPermissions.ViewLabels,
                    AppPermissions.CreateLabel,
                    AppPermissions.EditLabel,
                    AppPermissions.DeleteLabel,
                    AppPermissions.ViewTimeline
                }
            },
            {
                UserRole.IndividualUser,
                new List<string>
                {
                    AppPermissions.ViewTasks,
                    AppPermissions.CreateTask,
                    AppPermissions.EditTask,
                    AppPermissions.DeleteTask,
                    AppPermissions.ViewLabels,
                    AppPermissions.CreateLabel,
                    AppPermissions.EditLabel,
                    AppPermissions.DeleteLabel,
                    AppPermissions.ViewTimeline
                }
            }
        };

        public static List<string> GetDefaultPermissions(UserRole role)
        {
            return Defaults.TryGetValue(role, out var permissions) ? permissions : new List<string>();
        }
    }
}
