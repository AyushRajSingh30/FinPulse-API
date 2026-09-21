namespace taskmanager.Application.DTOs.RequestDto
{
    public class DashboardFilterDto
    {
        /// <summary>
        /// Preset day range (e.g., 7, 30, 90, 365).
        /// </summary>
        public int Days { get; set; } = 30;

        /// <summary>
        /// Specific year filter (e.g., 2026, 2025).
        /// </summary>
        public int? Year { get; set; }

        /// <summary>
        /// Specific month filter (1 to 12) to be used alone or combined with Year (e.g., Month = 8 for August).
        /// </summary>
        public int? Month { get; set; }
    }
}
