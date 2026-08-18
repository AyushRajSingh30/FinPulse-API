using leadtracker.Domain.Enums;
using System.Collections.Generic;

namespace leadtracker.Domain.Common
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
                    AppPermissions.ViewLeads,
                    AppPermissions.CreateLead,
                    AppPermissions.EditLead,
                    AppPermissions.DeleteLead,
                    AppPermissions.ViewTasks,
                    AppPermissions.CreateTask,
                    AppPermissions.EditTask,
                    AppPermissions.DeleteTask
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
                    AppPermissions.ViewLeads,
                    AppPermissions.CreateLead,
                    AppPermissions.EditLead,
                    AppPermissions.DeleteLead,
                    AppPermissions.ViewTasks,
                    AppPermissions.CreateTask,
                    AppPermissions.EditTask,
                    AppPermissions.DeleteTask
                }
            },
            {
                UserRole.SaleRep,
                new List<string>
                {
                    AppPermissions.ViewUsers,
                    AppPermissions.ViewCompany,
                    AppPermissions.ViewLeads,
                    AppPermissions.CreateLead,
                    AppPermissions.EditLead,
                    AppPermissions.ViewTasks,
                    AppPermissions.CreateTask,
                    AppPermissions.EditTask,
                    AppPermissions.DeleteTask
                }
            },
            {
                UserRole.IndividualUser,
                new List<string>
                {
                    AppPermissions.ViewLeads,
                    AppPermissions.CreateLead,
                    AppPermissions.EditLead,
                    AppPermissions.DeleteLead,
                    AppPermissions.ViewTasks,
                    AppPermissions.CreateTask,
                    AppPermissions.EditTask,
                    AppPermissions.DeleteTask
                }
            }
        };

        public static List<string> GetDefaultPermissions(UserRole role)
        {
            return Defaults.TryGetValue(role, out var permissions) ? permissions : new List<string>();
        }
    }
}
