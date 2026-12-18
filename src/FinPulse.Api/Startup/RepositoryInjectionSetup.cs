using FinPulse.Application.Interfaces.Repositories;
using FinPulse.Infrastructure.Repositories;

namespace FinPulse.Api.Startup
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    internal static class RepositoryInjectionSetup
    {
        internal static IServiceCollection AddRepositoryInjection(this IServiceCollection services)
        {
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
            services.AddScoped<IUserOtpRepository, UserOtpRepository>();
            services.AddScoped<ICompanyRepository, CompanyRepository>();
            services.AddScoped<IUserInvitedRepository, UserInvitedRepository>();
            services.AddScoped<IRolePermissionRepository, RolePermissionRepository>();
            services.AddScoped<ITimelineRepository, TimelineRepository>();
            services.AddScoped<IEmailConfigurationRepository, EmailConfigurationRepository>();
            services.AddScoped<IFinanceTransactionRepository, FinanceTransactionRepository>();
            services.AddScoped<ICreditCardRepository, CreditCardRepository>();
            services.AddScoped<IFinanceCategoryRepository, FinanceCategoryRepository>();
            services.AddScoped<IFinanceBudgetRepository, FinanceBudgetRepository>();
            services.AddScoped<IRecurringTransactionRepository, RecurringTransactionRepository>();
            services.AddScoped<IFinanceAnalyticsRepository, FinanceAnalyticsRepository>();
            services.AddScoped<ILoanRepository, LoanRepository>();
            services.AddScoped<IInvestmentRepository, InvestmentRepository>();
            services.AddScoped<IFinancialGoalRepository, FinancialGoalRepository>();
            services.AddScoped<IGoalCategoryRepository, GoalCategoryRepository>();
            services.AddScoped<INetWorthSnapshotRepository, NetWorthSnapshotRepository>();
            services.AddScoped<IInvestmentTransactionRepository, InvestmentTransactionRepository>();
            services.AddScoped<IMcpAccessTokenRepository, McpAccessTokenRepository>();

            return services;
        }
    }
}
