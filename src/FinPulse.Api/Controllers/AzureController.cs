using Asp.Versioning;
using FinPulse.Api.Authorization.Attributes;
using FinPulse.Application.DTOs.Common;
using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.DTOs.ResponseDto;
using FinPulse.Application.Interfaces.Services;
using FinPulse.Application.Logging;
using FinPulse.Domain.Common;
using FinPulse.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Net;

namespace FinPulse.Api.Controllers
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = FinPulse.Application.Interfaces.Services.ILoggerProvider;

    [ApiVersion("1.0")]
    [ApiController]
    [Authorize]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class AzureController : BaseController
    {
        private readonly IAzureService _azureServices;
        private readonly ILogger _logger;
        public AzureController(ILoggerProvider loggerHelper, IAzureService azureServices)
        {
            _azureServices = azureServices;
            _logger = loggerHelper.GetLogger<AzureController>();
        }

        [HttpPost("upload/blob")]
        public async Task<IActionResult> UploadBlob([FromForm] UploadBlobDto File, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var file = File.File;
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();
            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { fileName = file.FileName, contentType = file.ContentType, length = file.Length }, _logger, nameof(UploadBlob), watch);

                await _azureServices.UploadBlobAsync(loggingProperties, file, cancellationToken);
                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = string.Format(AppMessage.BlobUploadSuccessFormat, file.FileName);
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(UploadBlob), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(UploadBlob), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(UploadBlob), watch);
            }
            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError });
        }

        [HttpDelete("delete/{blobName}")]
        public async Task<IActionResult> DeleteBlob(string blobName, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { blobName }, _logger, nameof(DeleteBlob), watch);

                var deleted = await _azureServices.DeleteBlobAsync(loggingProperties, blobName, cancellationToken);
                if (!deleted)
                {
                    throw AppException.NotFound(string.Format(AppMessage.BlobNotFoundFormat, blobName));
                }

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = string.Format(AppMessage.BlobDeleteSuccessFormat, blobName);
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(DeleteBlob), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(DeleteBlob), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(DeleteBlob), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError });
        }
    }
}
