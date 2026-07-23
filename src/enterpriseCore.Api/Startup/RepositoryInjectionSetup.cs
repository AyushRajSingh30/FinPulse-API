using enterpriseCore.Api.Repository;
using enterpriseCore.Api.Repository.Interfaces;

namespace enterpriseCore.Api.Startup
{
    internal static class RepositoryInjectionSetup
    {
        internal static IServiceCollection AddRepositoryInjection(this IServiceCollection services)
        {
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
            services.AddScoped<IUserOtpRepository, UserOtpRepository>();
            services.AddScoped<IUserInvitedRepository, UserInvitedRepository>();

            return services;
        }
    }
}
