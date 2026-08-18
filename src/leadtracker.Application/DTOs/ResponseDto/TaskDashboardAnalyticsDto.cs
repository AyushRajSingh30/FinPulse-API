namespace leadtracker.Application.DTOs.ResponseDto
{
    public class TaskDashboardAnalyticsDto
    {
        public int TotalTasks { get; set; }
        public int CompletedTasksCount { get; set; }
        public int PendingTasksCount { get; set; }
        public int InProgressTasksCount { get; set; }
        public double CompletionRatePercentage { get; set; }
        public int OverdueTasksCount { get; set; }

        public Dictionary<string, int> TasksByPriority { get; set; } = new();
        public Dictionary<string, int> TasksByLabel { get; set; } = new();
        public List<DailyVelocityDto> DailyCompletionVelocity { get; set; } = new();
    }

    public class DailyVelocityDto
    {
        public string Date { get; set; } = string.Empty;
        public int CompletedCount { get; set; }
        public int CreatedCount { get; set; }
    }
}
