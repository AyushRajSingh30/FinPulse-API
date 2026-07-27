using leadtracker.Application.Interfaces.Repositories;
using leadtracker.Infrastructure.Repositories;

namespace leadtracker.Api.Startup
{
    internal static class RepositoryInjectionSetup
    {
        internal static IServiceCollection AddRepositoryInjection(this IServiceCollection services)
        {
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
            services.AddScoped<IUserOtpRepository, UserOtpRepository>();
            services.AddScoped<IUserInvitedRepository, UserInvitedRepository>();
            services.AddScoped<ICompanyRepository, CompanyRepository>();

            return services;
        }
    }
}
