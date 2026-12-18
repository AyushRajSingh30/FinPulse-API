using FinPulse.Application.Interfaces.Services;
using FinPulse.Application.Services;
using FinPulse.Application.Services.Calculations;
using FinPulse.Infrastructure.Encryption;
using FinPulse.Infrastructure.Logging;
using FinPulse.Infrastructure.Services;

namespace FinPulse.Api.Startup
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    internal static class ServiceInjectionSetup
    {
        internal static IServiceCollection AddServiceInjection(this IServiceCollection services)
        {
            services.AddScoped<IAzureService, AzureService>();
            services.AddScoped<IJwtUtils, JwtUtils>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<ICompanyService, CompanyService>();
            services.AddScoped<IEncryption, Encrypt>();
            services.AddScoped<IEmailService, EmailService>();
            services.AddScoped<IRolePermissionService, RolePermissionService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IReferenceTokenService, ReferenceTokenService>();
            services.AddScoped<ITimelineService, TimelineService>();
            services.AddScoped<IEmailConfigurationService, EmailConfigurationService>();
            services.AddScoped<IFinanceTransactionService, FinanceTransactionService>();
            services.AddScoped<ICreditCardService, CreditCardService>();
            services.AddScoped<IFinanceCategoryService, FinanceCategoryService>();
            services.AddScoped<IFinanceBudgetService, FinanceBudgetService>();
            services.AddScoped<IRecurringTransactionService, RecurringTransactionService>();
            services.AddScoped<IFinanceAnalyticsService, FinanceAnalyticsService>();
            services.AddScoped<ILoanCalculationService, LoanCalculationService>();
            services.AddScoped<IInvestmentCalculationService, InvestmentCalculationService>();
            services.AddScoped<IGoalCalculationService, GoalCalculationService>();
            services.AddScoped<INetWorthCalculationService, NetWorthCalculationService>();
            services.AddScoped<ILoanService, LoanService>();
            services.AddScoped<IWealthService, WealthService>();
            services.AddScoped<IOverviewService, OverviewService>();
            services.AddScoped<IMcpAccessTokenService, McpAccessTokenService>();
            services.AddScoped<ISocialTokenValidator, GoogleTokenValidator>();
            services.AddScoped<ISocialTokenValidator, MicrosoftTokenValidator>();
            services.AddScoped<FinPulse.Application.Interfaces.Services.ILoggerProvider, LoggerProvider>();

            return services;
        }
    }
}
