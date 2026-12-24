using Hangfire;
using Hangfire.Mongo;
using Hangfire.Mongo.Migration.Strategies;
using Hangfire.Mongo.Migration.Strategies.Backup;
using MongoDB.Driver;
using FinPulse.Api.Services;
using FinPulse.Domain.Common;

namespace FinPulse.Api.Startup
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    internal static class HangfireSetup
    {
        internal static IServiceCollection AddHangfireConfiguration(this IServiceCollection services, IConfiguration configuration)
        {
            var connectionUri = configuration[Constants.MongoDb.ConnectionUri];
            var databaseName = configuration[Constants.MongoDb.DatabaseName];
            if (string.IsNullOrWhiteSpace(connectionUri) || string.IsNullOrWhiteSpace(databaseName))
                return services;

            services.AddScoped<WealthAutomationService>();
            services.AddHangfire((sp, config) =>
            {
                var client = sp.GetRequiredService<IMongoClient>();
                var storageOptions = new MongoStorageOptions
                {
                    MigrationOptions = new MongoMigrationOptions
                    {
                        MigrationStrategy = new MigrateMongoMigrationStrategy(),
                        BackupStrategy = new CollectionMongoBackupStrategy()
                    },
                    Prefix = "hangfire",
                    CheckConnection = false
                };

                config
                    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                    .UseSimpleAssemblyNameTypeSerializer()
                    .UseRecommendedSerializerSettings()
                    .UseMongoStorage(client, databaseName, storageOptions);
            });

            services.AddHangfireServer();
            return services;
        }

        internal static WebApplication UseHangfireJobs(this WebApplication app)
        {
            var recurringJobManager = app.Services.GetService<IRecurringJobManager>();
            if (recurringJobManager == null) return app;

            recurringJobManager.AddOrUpdate<WealthAutomationService>(
                "wealth-auto-sip-and-nav-sync",
                svc => svc.RunCycleAsync(CancellationToken.None),
                "0 */6 * * *");

            return app;
        }
    }
}
