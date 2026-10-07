using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Services;
using taskmanager.Infrastructure.Encryption;
using taskmanager.Infrastructure.Logging;
using taskmanager.Infrastructure.Services;

namespace taskmanager.Api.Startup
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
            services.AddScoped<ITaskService, TaskService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<ITimelineService, TimelineService>();
            services.AddScoped<ILabelService, LabelService>();
            services.AddScoped<IEmailConfigurationService, EmailConfigurationService>();
            services.AddScoped<INotepadService, NotepadService>();
            services.AddScoped<IFinanceService, FinanceService>();
            services.AddScoped<IMcpAccessTokenService, McpAccessTokenService>();
            services.AddScoped<ISocialTokenValidator, GoogleTokenValidator>();
            services.AddScoped<ISocialTokenValidator, MicrosoftTokenValidator>();
            services.AddScoped<taskmanager.Application.Interfaces.Services.ILoggerProvider, LoggerProvider>();

            return services;
        }
    }
}
