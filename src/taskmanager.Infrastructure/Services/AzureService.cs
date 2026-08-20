using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using System.Diagnostics;

namespace taskmanager.Infrastructure.Services
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

    public class AzureService : IAzureService
    {
        private readonly BlobServiceClient _blobServiceClient;
        private readonly string _containerName;
        private readonly IHostEnvironment _environment;
        private readonly ILogger _logger;

        public AzureService(BlobServiceClient blobServiceClient, IConfiguration configuration, IHostEnvironment environment, ILoggerProvider logger)
        {
            _blobServiceClient = blobServiceClient;
            _containerName = configuration[Constants.Azure.StorageContainerName] ?? throw new ArgumentNullException("AzureStorage:ContainerName is not configured.");
            _environment = environment;
            _logger = logger.GetLogger<AzureService>();
        }

        public async Task UploadBlobAsync(LoggingProperties loggingProperties, IFormFile file, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(UploadBlobAsync), watch.ElapsedMilliseconds);

                var containerClient = await GetOrCreateContainerClientAsync(cancellationToken);
                var blobClient = containerClient.GetBlobClient(file.FileName);

                var options = new BlobUploadOptions
                {
                    HttpHeaders = new BlobHttpHeaders { ContentType = file.ContentType }
                };

                using (var stream = file.OpenReadStream())
                {
                    await blobClient.UploadAsync(stream, options, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(UploadBlobAsync), ex.Message);

                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(UploadBlobAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<bool> DeleteBlobAsync(LoggingProperties loggingProperties, string blobName, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionStart, nameof(DeleteBlobAsync), watch.ElapsedMilliseconds);

                var containerClient = await GetOrCreateContainerClientAsync(cancellationToken);
                var blobClient = containerClient.GetBlobClient(blobName);
                return await blobClient.DeleteIfExistsAsync(cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties)
                    .Error(LogMessages.ErrorOccurred, nameof(DeleteBlobAsync), ex.Message);

                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties)
                    .Debug(LogMessages.MethodExecutionEnd, nameof(DeleteBlobAsync), watch.ElapsedMilliseconds);
            }
        }

        #region Private Method
        /// <summary>
        /// Gets an existing Azure Blob Container client or creates one if it does not exist (in non-production environments).
        /// Uses DefaultAzureCredential in production and the configured connection string in development.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task that represents the asynchronous operation, returning the configured <see cref="BlobContainerClient"/>.</returns>
        private async Task<BlobContainerClient> GetOrCreateContainerClientAsync(CancellationToken cancellationToken)
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
            if (!_environment.IsProduction())
            {
                await containerClient.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken);
            }
            return containerClient;
        }
        #endregion
    }
}
