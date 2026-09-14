using MongoDB.Bson.Serialization.Attributes;

namespace taskmanager.Application.DTOs.ResponseDto
{
    [BsonIgnoreExtraElements]
    public class TaskDashboardAnalyticsDto
    {
        [BsonElement("totalTasks")]
        public int TotalTasks { get; set; }

        [BsonElement("completedTasksCount")]
        public int CompletedTasksCount { get; set; }

        [BsonElement("pendingTasksCount")]
        public int PendingTasksCount { get; set; }

        [BsonElement("inProgressTasksCount")]
        public int InProgressTasksCount { get; set; }

        [BsonElement("completionRatePercentage")]
        public double CompletionRatePercentage { get; set; }

        [BsonElement("overdueTasksCount")]
        public int OverdueTasksCount { get; set; }

        [BsonElement("tasksByPriority")]
        public Dictionary<string, int> TasksByPriority { get; set; } = new();

        [BsonElement("tasksByLabel")]
        public Dictionary<string, int> TasksByLabel { get; set; } = new();

        [BsonElement("dailyCompletionVelocity")]
        public List<DailyVelocityDto> DailyCompletionVelocity { get; set; } = new();
    }

    [BsonIgnoreExtraElements]
    public class DailyVelocityDto
    {
        [BsonElement("date")]
        public string Date { get; set; } = string.Empty;

        [BsonElement("completedCount")]
        public int CompletedCount { get; set; }

        [BsonElement("createdCount")]
        public int CreatedCount { get; set; }
    }
}
