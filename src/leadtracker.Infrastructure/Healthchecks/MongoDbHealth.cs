using leadtracker.Domain.Common;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Driver;

namespace leadtracker.Infrastructure.Healthchecks
{
    public class MongoDbHealth : IHealthCheck
    {
        private readonly IMongoClient _mongoClient;
        public MongoDbHealth(IMongoClient mongoClient)
        {
            _mongoClient = mongoClient;
        }
        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                await _mongoClient.ListDatabaseNamesAsync(cancellationToken);

                return HealthCheckResult.Healthy(AppMessage.MongoDbHealthy);
            }
            catch (Exception ex)
            {
                return HealthCheckResult.Unhealthy(AppMessage.MongoDbUnhealthy, ex);
            }
        }
    }
}
