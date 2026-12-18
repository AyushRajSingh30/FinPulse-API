namespace FinPulse.Domain.Common
{
    public class Constants
    {
        public const string Environment = "Environment";

        // Azure 
        public static class Azure
        {
            public const string StorageConnectionString = "AzureStorage:ConnectionString";
            public const string StorageContainerName = "AzureStorage:ContainerName";
            public const string StorageBlobServiceUrl = "AzureStorage:BlobServiceUrl";
        }

        // MongoDB
        public static class MongoDb
        {
            public const string ConnectionUri = "MongoDb:DbConnectionUri";
            public const string DatabaseName = "MongoDb:DatabaseName";
        }

        // MongoDb Collection
        public static class Collection
        {
            public const string Users = "users";
            public const string RefreshTokens = "refreshTokens";
            public const string UserOtps = "userOtps";
            public const string UserInvited = "userInvited";
            public const string Company = "company";
            public const string RolePermissions = "rolePermissions";
            public const string Tasks = "tasks";
            public const string Timelines = "timelines";
            public const string Labels = "labels";
            public const string EmailConfigurations = "emailConfigurations";
            public const string NotepadNotes = "notepadNotes";

            // Finance Collections
            public const string FinanceTransactions = "financeTransactions";
            public const string CreditCards = "creditCards";
            public const string FinanceCategories = "financeCategories";
            public const string FinanceBudgets = "financeBudgets";
            public const string RecurringTransactions = "recurringTransactions";
            public const string Loans = "loans";
            public const string LoanTransactions = "loanTransactions";
            public const string Investments = "investments";
            public const string InvestmentTransactions = "investmentTransactions";
            public const string FinancialGoals = "financialGoals";
            public const string GoalCategories = "goalCategories";
            public const string NetWorthSnapshots = "netWorthSnapshots";

            // MCP Collections
            public const string McpAccessTokens = "mcpAccessTokens";
        }

        // JWT
        public static class Jwt
        {
            public const string Audience = "JWT:ValidAudience";
            public const string Issuer = "JWT:ValidIssuer";
            public const string Secret = "JWT:Secret";
            public const string InviteSecret = "JWT:InviteSecret";
            public const string AccessTokenTtl = "JWT:AccessTokenTTL";
            public const string RefreshTokenTtl = "JWT:RefreshTokenTTL";
            public const string InviteTokenTtl = "JWT:InviteTokenTTL";
        }

        // Password Hashing
        public const string HashKey = "Hashing:Key";

        // Social Logins
        public static class Social
        {
            public const string GoogleClientId = "Google:ClientId";
            public const string MicrosoftClientId = "Microsoft:ClientId";
        }

        // System Users
        public static class SystemUsers
        {
            public const string ExternalUser = "SystemUsers:ExternalUser";
            public const string ExternalCompanyId = "SystemUsers:ExternalCompanyId";
        }

        // Frontend
        public static class Frontend
        {
            public const string AcceptInviteUrl = "Frontend:AcceptInviteUrl";
        }
    }
}

