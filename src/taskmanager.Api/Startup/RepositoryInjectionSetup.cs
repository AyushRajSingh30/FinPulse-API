using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Infrastructure.Repositories;

namespace taskmanager.Api.Startup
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
            services.AddScoped<ITaskRepository, TaskRepository>();
            services.AddScoped<ITimelineRepository, TimelineRepository>();
            services.AddScoped<ILabelRepository, LabelRepository>();
            services.AddScoped<IEmailConfigurationRepository, EmailConfigurationRepository>();
            services.AddScoped<INotepadRepository, NotepadRepository>();
            services.AddScoped<IFinanceRepository, FinanceRepository>();
            services.AddScoped<IMcpAccessTokenRepository, McpAccessTokenRepository>();

            return services;
        }
    }
}
