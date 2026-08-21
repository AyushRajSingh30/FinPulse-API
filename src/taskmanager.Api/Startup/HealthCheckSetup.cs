using taskmanager.Infrastructure.Healthchecks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
using MongoDB.Driver;

namespace taskmanager.Api.Startup
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    internal static class HealthCheckSetup
    {
        internal static IServiceCollection AddHealthCheckerServices(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddHealthChecks().AddMongoDb(
                sp => sp.GetRequiredService<IMongoClient>(),
                name: "MongoDb",
                timeout: TimeSpan.FromSeconds(5))
             .AddCheck<AzureBlobHealth>("AzureBlobStorage", timeout: TimeSpan.FromSeconds(5));

            return services;
        }

        internal static WebApplication MapHealthChecksConfiguration(this WebApplication app)
        {
            app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
            {
                ResponseWriter = async (context, report) =>
                {
                    context.Response.ContentType = "application/json";
                    var response = new
                    {
                        status = report.Status.ToString(),
                        checks = report.Entries.Select(entry => new
                        {
                            name = entry.Key,
                            status = entry.Value.Status.ToString(),
                            duration = entry.Value.Duration.TotalSeconds + "ms",
                        }),
                        totalDuration = report.TotalDuration.TotalSeconds
                    };
                    await context.Response.WriteAsJsonAsync(response);
                }
            }).RequireRateLimiting("health-policy");

            return app;
        }
    }
}
