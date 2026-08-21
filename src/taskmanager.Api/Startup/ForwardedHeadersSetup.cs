using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;

namespace taskmanager.Api.Startup
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    internal static class ForwardedHeadersSetup
    {
        internal static IServiceCollection AddForwardedHeadersConfiguration(this IServiceCollection services)
        {
            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

                // Clear known networks and proxies so headers forwarded from Cloudflare / Load Balancers are trusted
                options.KnownNetworks.Clear();
                options.KnownProxies.Clear();
                options.ForwardLimit = null;
            });

            return services;
        }

        internal static WebApplication UseForwardedHeadersConfiguration(this WebApplication app)
        {
            app.UseForwardedHeaders();
            return app;
        }
    }
}
