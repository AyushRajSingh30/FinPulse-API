using Azure.Identity;
using Azure.Storage.Blobs;
using leadtracker.Domain.Common;

namespace leadtracker.Api.Startup
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    internal static class AzureBlobSetup
    {
        internal static IServiceCollection AddAzureBlobConfiguration(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddSingleton(sp =>
            {
                var env = sp.GetRequiredService<IHostEnvironment>();

                if (env.IsProduction())
                {
                    var blobServiceUrl = configuration[Constants.Azure.StorageBlobServiceUrl]
                        ?? throw new ArgumentNullException("AzureStorage:BlobServiceUrl is not configured.");
                    return new BlobServiceClient(new Uri(blobServiceUrl), new DefaultAzureCredential());
                }
                else
                {
                    var connectionString = configuration[Constants.Azure.StorageConnectionString]
                        ?? throw new ArgumentNullException("AzureStorage:ConnectionString is not configured.");
                    return new BlobServiceClient(connectionString);
                }
            });

            return services;
        }
    }
}
