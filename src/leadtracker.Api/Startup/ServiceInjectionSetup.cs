using leadtracker.Api.Encryption;
using leadtracker.Api.Authorization.Jwt;
using leadtracker.Api.Authorization.SocialAuth;
using LeadTracker.Services;
using LeadTracker.Services.Interface;
using LeadTracker.Logging;

namespace leadtracker.Api.Startup
{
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
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IReferenceTokenService, ReferenceTokenService>();
            services.AddScoped<ISocialTokenValidator, GoogleTokenValidator>();
            services.AddScoped<ISocialTokenValidator, MicrosoftTokenValidator>();
            services.AddScoped<LeadTracker.Logging.ILoggerProvider, LoggerProvider>();

            return services;
        }
    }
}
