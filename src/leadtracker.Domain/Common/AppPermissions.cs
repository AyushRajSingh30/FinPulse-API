namespace leadtracker.Domain.Common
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

        // Lead Management
        public const string ViewLeads = "ViewLeads";
        public const string CreateLead = "CreateLead";
        public const string EditLead = "EditLead";
        public const string DeleteLead = "DeleteLead";
    }
}
