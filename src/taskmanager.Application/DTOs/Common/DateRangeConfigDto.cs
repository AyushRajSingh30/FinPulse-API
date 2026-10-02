namespace taskmanager.Application.DTOs.Common
{
    /// <summary>
    /// Holds the computed date range configuration for dashboard analytics queries.
    /// Built by the service layer from <see cref="RequestDto.DashboardFilterDto"/> to separate
    /// date/calendar business logic from persistence concerns.
    /// </summary>
    public class DateRangeConfigDto
    {
        /// <summary>
        /// The inclusive start of the date window (UTC).
        /// </summary>
        public DateTime StartDateUtc { get; set; }

        /// <summary>
        /// The inclusive end of the date window (UTC).
        /// </summary>
        public DateTime EndDateUtc { get; set; }

        /// <summary>
        /// MongoDB $dateToString format for grouping (e.g. "%Y-%m" for monthly, "%Y-%m-%d" for daily).
        /// </summary>
        public string DateGroupingFormat { get; set; } = string.Empty;

        /// <summary>
        /// The current UTC time snapshot used for overdue calculations and relative date logic.
        /// Captured once at computation time for consistency across the entire query.
        /// </summary>
        public DateTime NowUtc { get; set; }

        /// <summary>
        /// Ordered display buckets for the velocity chart (one per day or month in the date window).
        /// </summary>
        public List<DateBucketDto> Buckets { get; set; } = new();
    }

    /// <summary>
    /// A single bucket entry for the dashboard velocity chart.
    /// </summary>
    public class DateBucketDto
    {
        /// <summary>
        /// Machine-readable key matching the MongoDB $dateToString output (e.g. "2026-08" or "2026-08-15").
        /// </summary>
        public string DateKey { get; set; } = string.Empty;

        /// <summary>
        /// Human-readable label for the UI (e.g. "Aug" or "Aug 15").
        /// </summary>
        public string DisplayDate { get; set; } = string.Empty;
    }
}
