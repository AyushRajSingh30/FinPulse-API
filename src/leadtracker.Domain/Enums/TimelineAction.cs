using System.ComponentModel;

namespace leadtracker.Domain.Enums
{
    public enum TimelineAction
    {
        [Description("Entity created")]
        Created = 1,

        [Description("Entity updated")]
        Updated = 2,

        [Description("Entity deleted")]
        Deleted = 3,

        [Description("Status changed")]
        StatusChanged = 4,

        [Description("Archived")]
        Archived = 5,

        [Description("Pinned or unpinned")]
        Pinned = 6,

        [Description("User invited")]
        Invited = 7,

        [Description("User logged in")]
        Login = 8,

        [Description("User logged out")]
        Logout = 9,

        [Description("User verified")]
        Verified = 10
    }
}
