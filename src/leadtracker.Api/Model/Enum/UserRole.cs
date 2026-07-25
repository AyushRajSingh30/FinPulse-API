using System.ComponentModel;

namespace leadtracker.Api.Model.Enum
{
    public enum UserRole
    {
        [Description("Manages the entire platform.")]
        SuperAdmin = 1,
        [Description("Belongs to one company and manages that company")]
        Admin = 2,
        [Description("Belongs to one company and works under the Company Admin.")]
        SaleRep = 3,
        [Description("User works alone and is not part of any company.")]
        IndividualUser = 4,
    }
}
