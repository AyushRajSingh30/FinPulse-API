using System.ComponentModel;

namespace leadtracker.Domain.Enums
{
    public enum EntityType
    {
        [Description("User entity")]
        User = 1,

        [Description("Company entity")]
        Company = 2,

        [Description("Task entity")]
        Task = 3,

        [Description("System entity")]
        System = 4,

        [Description("Global entity")]
        Global = 5
    }
}
