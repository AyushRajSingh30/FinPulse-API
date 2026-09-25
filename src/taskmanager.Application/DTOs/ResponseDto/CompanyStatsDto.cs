namespace taskmanager.Application.DTOs.ResponseDto
{
    public class CompanyStatsDto
    {
        public long UsersCount { get; set; }
        public string UsersLimit { get; set; } = "Unlimited";
        public long TasksCount { get; set; }
        public string TasksLimit { get; set; } = "Unlimited";
        public double StorageUsedGb { get; set; } = 0.15;
        public double StorageTotalGb { get; set; } = 500.0;
        public long WhatsAppUsed { get; set; } = 11;
        public long WhatsAppTotal { get; set; } = 5000;
        public long CardScansUsed { get; set; } = 53;
        public long CardScansTotal { get; set; } = 5000;
    }
}
