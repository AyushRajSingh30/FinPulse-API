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
    public class TimelineController : BaseController
    {
        private readonly ITimelineService _timelineService;
        private readonly ILogger _logger;

        public TimelineController(ILoggerProvider loggerHelper, ITimelineService timelineService)
        {
            _timelineService = timelineService;
            _logger = loggerHelper.GetLogger<TimelineController>();
        }

        /// <summary>
        /// Manually records a custom timeline activity event.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateTimelineEvent([FromBody] CreateTimelineEventDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { dto.EntityType, dto.EntityId, dto.Action, dto.Title }, _logger, nameof(CreateTimelineEvent), watch);

                var createdEvent = await _timelineService.RecordActivityAsync(loggingProperties, dto, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.Created;
                response.Message = AppMessage.TimelineEventRecordSuccess;
                response.Data = createdEvent;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(CreateTimelineEvent), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(CreateTimelineEvent), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(CreateTimelineEvent), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Retrieves paginated activity timeline logs matching filter criteria.
        /// </summary>
        [ValidatePagination]
        [HttpGet]
        public async Task<IActionResult> GetTimeline([FromQuery] TimelineFilterDto filter, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { filter.EntityType, filter.EntityId, filter.Action, filter.SearchQuery }, _logger, nameof(GetTimeline), watch);

                var timeline = await _timelineService.GetTimelineAsync(loggingProperties, filter, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.TimelineEventsFetchSuccess;
                response.Data = timeline;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetTimeline), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetTimeline), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetTimeline), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Retrieves a single timeline event by its unique ID.
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id }, _logger, nameof(GetById), watch);

                var timelineEvent = await _timelineService.GetByIdAsync(loggingProperties, id, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.TimelineEventFetchSuccess;
                response.Data = timelineEvent;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetById), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetById), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetById), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Deletes a timeline event by its ID.
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTimelineEvent(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id }, _logger, nameof(DeleteTimelineEvent), watch);

                await _timelineService.DeleteTimelineEventAsync(loggingProperties, id, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = AppMessage.TimelineEventDeleteSuccess;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(DeleteTimelineEvent), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(DeleteTimelineEvent), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(DeleteTimelineEvent), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError });
        }
    }
}
