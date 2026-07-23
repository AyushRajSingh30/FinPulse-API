using enterpriseCore.Api.Encryption;
using enterpriseCore.Api.Authorization.Jwt;
using enterpriseCore.Api.Authorization.SocialAuth;
using EnterpriseCore.Services;
using EnterpriseCore.Services.Interface;
using EnterpriseCore.Logging;

namespace enterpriseCore.Api.Startup
{
    internal static class ServiceInjectionSetup
    {
        internal static IServiceCollection AddServiceInjection(this IServiceCollection services)
        {
            services.AddScoped<IAzureService, AzureService>();
            services.AddScoped<IJwtUtils, JwtUtils>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IEncryption, Encrypt>();
            services.AddScoped<IEmailService, EmailService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IReferenceTokenService, ReferenceTokenService>();
            services.AddScoped<ISocialTokenValidator, GoogleTokenValidator>();
            services.AddScoped<ISocialTokenValidator, MicrosoftTokenValidator>();
            services.AddScoped<EnterpriseCore.Logging.ILoggerProvider, LoggerProvider>();

            return services;
        }
    }
}
