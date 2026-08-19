using leadtracker.Application.Interfaces.Services;
using leadtracker.Application.Services;
using leadtracker.Infrastructure.Encryption;
using leadtracker.Infrastructure.Logging;
using leadtracker.Infrastructure.Services;

namespace leadtracker.Api.Startup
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
            services.AddScoped<ITimelineService, TimelineService>();
            services.AddScoped<ISocialTokenValidator, GoogleTokenValidator>();
            services.AddScoped<ISocialTokenValidator, MicrosoftTokenValidator>();
            services.AddScoped<leadtracker.Application.Interfaces.Services.ILoggerProvider, LoggerProvider>();

            return services;
        }
    }
}
