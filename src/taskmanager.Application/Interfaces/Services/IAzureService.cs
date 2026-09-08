using taskmanager.Application.DTOs.Common;
using Microsoft.AspNetCore.Http;

namespace taskmanager.Application.Interfaces.Services
{
    /// <summary>
    /// Service interface for interacting with Azure Blob Storage (uploading and deleting files).
    /// </summary>
    public interface IAzureService
    {
        /// <summary>
        /// Asynchronously uploads a file to the container.
        /// </summary>
        /// <param name="loggingProperties">Common logging properties.</param>
        /// <param name="file">The upload file containing stream data and headers.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task representing the asynchronous upload operation.</returns>
        Task UploadBlobAsync(LoggingProperties loggingProperties, IFormFile file, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously deletes a blob from the container if it exists.
        /// </summary>
        /// <param name="loggingProperties">Common logging properties.</param>
        /// <param name="blobName">The name of the blob to delete.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task that represents the asynchronous operation, containing true if the blob was deleted; false if the blob did not exist.</returns>
        Task<bool> DeleteBlobAsync(LoggingProperties loggingProperties, string blobName, CancellationToken cancellationToken = default);
    }
}
