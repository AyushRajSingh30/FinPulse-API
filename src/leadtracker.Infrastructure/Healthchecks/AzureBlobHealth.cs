using Azure.Storage.Blobs;
using leadtracker.Domain.Common;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace leadtracker.Infrastructure.Healthchecks
{
    public class AzureBlobHealth : IHealthCheck
    {
        private readonly BlobServiceClient _clint;

        public AzureBlobHealth(BlobServiceClient clint)
        {
            _clint = clint;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                await _clint.GetPropertiesAsync(cancellationToken);
                return HealthCheckResult.Healthy(AppMessage.AzureBlobHealthy);
            }
            catch (Exception ex)
            {
                return HealthCheckResult.Unhealthy(AppMessage.AzureBlobUnhealthy, ex);
            }
        }
    }
}
