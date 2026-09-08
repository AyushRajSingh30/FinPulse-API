using System.Diagnostics;
using System.Net;
using Asp.Versioning;
using taskmanager.Api.Authorization.Attributes;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace taskmanager.Api.Controllers
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = taskmanager.Application.Interfaces.Services.ILoggerProvider;

    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/v{version:apiVersion}/[controller]")]
    [Authorize]
    public class LabelController : BaseController
    {
        private readonly ILabelService _labelService;
        private readonly ILogger _logger;

        public LabelController(ILoggerProvider loggerHelper, ILabelService labelService)
        {
            _labelService = labelService;
            _logger = loggerHelper.GetLogger<LabelController>();
        }

        /// <summary>
        /// Creates a new label.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateLabel([FromBody] CreateLabelDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { dto.Name, dto.Color }, _logger, nameof(CreateLabel), watch);

                var label = await _labelService.CreateLabelAsync(loggingProperties, dto, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.Created;
                response.Message = AppMessage.LabelCreateSuccess;
                response.Data = label;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(CreateLabel), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(CreateLabel), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(CreateLabel), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Retrieves a label by its unique identifier.
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetLabelById(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id }, _logger, nameof(GetLabelById), watch);

                var label = await _labelService.GetLabelByIdAsync(loggingProperties, id, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.LabelFetchSuccess;
                response.Data = label;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetLabelById), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetLabelById), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetLabelById), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Retrieves all labels matching search criteria with pagination.
        /// </summary>
        [ValidatePagination]
        [HttpGet]
        public async Task<IActionResult> GetLabels([FromQuery] LabelFilterDto filter, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { filter.SearchQuery, filter.PageNumber, filter.PageSize }, _logger, nameof(GetLabels), watch);

                var listResponse = await _labelService.GetLabelsAsync(loggingProperties, filter, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.LabelFetchListSuccess;
                response.Data = listResponse;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetLabels), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetLabels), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetLabels), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Updates an existing label.
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateLabel(string id, [FromBody] UpdateLabelDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id, dto.Name, dto.Color }, _logger, nameof(UpdateLabel), watch);

                var label = await _labelService.UpdateLabelAsync(loggingProperties, id, dto, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.LabelUpdateSuccess;
                response.Data = label;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(UpdateLabel), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(UpdateLabel), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(UpdateLabel), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Toggles the pin status of a label.
        /// </summary>
        [HttpPatch("{id}/pin")]
        public async Task<IActionResult> TogglePin(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id }, _logger, nameof(TogglePin), watch);

                var label = await _labelService.TogglePinAsync(loggingProperties, id, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.LabelPinUpdateSuccess;
                response.Data = label;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(TogglePin), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(TogglePin), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(TogglePin), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Deletes a label by its ID.
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteLabel(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id }, _logger, nameof(DeleteLabel), watch);

                await _labelService.DeleteLabelAsync(loggingProperties, id, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.LabelDeleteSuccess;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(DeleteLabel), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(DeleteLabel), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(DeleteLabel), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError });
        }
    }
}
