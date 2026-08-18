using System;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Driver;
using leadtracker.Domain.Common;

namespace leadtracker.Api.Startup
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    internal static class MongoDbSetup
    {
        internal static IServiceCollection AddMongoDbConfiguration(this IServiceCollection services, IConfiguration configuration)
        {
            // 1. Production-Grade BSON Conventions
            var pack = new ConventionPack
            {
                new CamelCaseElementNameConvention(),
                new IgnoreIfNullConvention(true),
                new EnumRepresentationConvention(BsonType.String),
                new IgnoreExtraElementsConvention(true)
            };
            ConventionRegistry.Register("LeadTrackerConventions", pack, t => true);

            // 2. Validate Configuration
            string connectionUri = configuration[Constants.MongoDb.ConnectionUri]
                ?? throw new InvalidOperationException("MongoDB ConnectionUri configuration is missing.");
            string databaseName = configuration[Constants.MongoDb.DatabaseName]
                ?? throw new InvalidOperationException("MongoDB DatabaseName configuration is missing.");

            // 3. Register IMongoClient with Connection Pool & Timeout tuning
            services.AddSingleton<IMongoClient, MongoClient>(sp =>
            {
                string rawUri = connectionUri.EndsWith("/") ? connectionUri : $"{connectionUri}/";
                string connectionString = rawUri.Contains(databaseName) ? rawUri : $"{rawUri}{databaseName}";

                var settings = MongoClientSettings.FromConnectionString(connectionString);

                settings.MaxConnectionPoolSize = 100;
                settings.MinConnectionPoolSize = 10;
                settings.MaxConnectionIdleTime = TimeSpan.FromMinutes(10);
                settings.ConnectTimeout = TimeSpan.FromSeconds(10);
                settings.ServerSelectionTimeout = TimeSpan.FromSeconds(10);

                return new MongoClient(settings);
            });

            // 4. Register IMongoDatabase directly in DI
            services.AddSingleton<IMongoDatabase>(sp =>
            {
                var client = sp.GetRequiredService<IMongoClient>();
                return client.GetDatabase(databaseName);
            });

            return services;
        }
    }
}
