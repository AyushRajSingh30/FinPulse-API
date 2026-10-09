namespace taskmanager.Domain.Common
{
    public static class AppPermissions
    {
        // User Management
        public const string ViewUsers = "ViewUsers";
        public const string CreateUser = "CreateUser";
        public const string EditUser = "EditUser";
        public const string DeleteUser = "DeleteUser";

        // Role Management
        public const string ManageRoles = "ManageRoles";

        // Company Management
        public const string ViewCompany = "ViewCompany";
        public const string ManageCompany = "ManageCompany";

        // Tenant Management (Special Permission)
        public const string ViewTenantManagement = "ViewTenantManagement";
        public const string ManageTenants = "ManageTenants";

        // Lead Management
        public const string ViewLeads = "ViewLeads";
        public const string CreateLead = "CreateLead";
        public const string EditLead = "EditLead";
        public const string DeleteLead = "DeleteLead";

        // Task Management
        public const string ViewTasks = "ViewTasks";
        public const string CreateTask = "CreateTask";
        public const string EditTask = "EditTask";
        public const string DeleteTask = "DeleteTask";

        // Label Management
        public const string ViewLabels = "ViewLabels";
        public const string CreateLabel = "CreateLabel";
        public const string EditLabel = "EditLabel";
        public const string DeleteLabel = "DeleteLabel";

        // Timeline Management
        public const string ViewTimeline = "ViewTimeline";

        // Email Configuration Management
        public const string ViewEmailConfig = "ViewEmailConfig";
        public const string ManageEmailConfig = "ManageEmailConfig";
    }
}
