using System.Diagnostics;
using System.Net;
using Asp.Versioning;
using leadtracker.Api.Authorization.Attributes;
using leadtracker.Application.DTOs.Common;
using leadtracker.Application.DTOs.RequestDto;
using leadtracker.Application.DTOs.ResponseDto;
using leadtracker.Application.Interfaces.Services;
using leadtracker.Application.Logging;
using leadtracker.Domain.Enums;
using leadtracker.Domain.Exceptions;
using TaskStatus = leadtracker.Domain.Enums.TaskStatus;
using Microsoft.AspNetCore.Mvc;

namespace leadtracker.Api.Controllers
{
    using ILogger = Serilog.ILogger;
    using ILoggerProvider = leadtracker.Application.Interfaces.Services.ILoggerProvider;

    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class TaskController : BaseController
    {
        private readonly ITaskService _taskService;
        private readonly ILogger _logger;

        public TaskController(ILoggerProvider loggerHelper, ITaskService taskService)
        {
            _taskService = taskService;
            _logger = loggerHelper.GetLogger<TaskController>();
        }

        /// <summary>
        /// Creates a new task note/checklist item.
        /// </summary>
        [leadtracker.Api.Authorization.Attributes.AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> CreateTask([FromBody] CreateTaskDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { dto.Title, dto.Status, dto.Priority }, _logger, nameof(CreateTask), watch);

                var task = await _taskService.CreateTaskAsync(loggingProperties, dto, loggingProperties.UserID, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.Created;
                response.Message = "Task created successfully.";
                response.Data = task;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(CreateTask), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(CreateTask), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(CreateTask), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Retrieves a task by its unique identifier.
        /// </summary>
        [leadtracker.Api.Authorization.Attributes.AllowAnonymous]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetTaskById(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id }, _logger, nameof(GetTaskById), watch);

                var task = await _taskService.GetTaskByIdAsync(loggingProperties, id, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = "Task fetched successfully.";
                response.Data = task;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetTaskById), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetTaskById), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetTaskById), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Retrieves all tasks matching filter criteria.
        /// </summary>
        [leadtracker.Api.Authorization.Attributes.AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> GetTasks([FromQuery] TaskFilterDto filter, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { filter.SearchQuery, filter.Status, filter.Priority, filter.Label }, _logger, nameof(GetTasks), watch);

                var tasks = await _taskService.GetTasksAsync(loggingProperties, filter, loggingProperties.UserID, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = "Tasks fetched successfully.";
                response.Data = tasks;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetTasks), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetTasks), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetTasks), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Retrieves task dashboard analytics (total, completed, pending, in-progress, velocity graphs).
        /// </summary>
        [leadtracker.Api.Authorization.Attributes.AllowAnonymous]
        [HttpGet("dashboard-analytics")]
        public async Task<IActionResult> GetDashboardAnalytics(CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, null, _logger, nameof(GetDashboardAnalytics), watch);

                var analytics = await _taskService.GetDashboardAnalyticsAsync(loggingProperties, loggingProperties.UserID, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = "Dashboard analytics fetched successfully.";
                response.Data = analytics;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(GetDashboardAnalytics), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(GetDashboardAnalytics), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(GetDashboardAnalytics), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Updates an existing task item.
        /// </summary>
        [leadtracker.Api.Authorization.Attributes.AllowAnonymous]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTask(string id, [FromBody] UpdateTaskDto dto, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id, dto.Title, dto.Status }, _logger, nameof(UpdateTask), watch);

                var task = await _taskService.UpdateTaskAsync(loggingProperties, id, dto, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = "Task updated successfully.";
                response.Data = task;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(UpdateTask), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(UpdateTask), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(UpdateTask), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Updates the completion status of a task.
        /// </summary>
        [leadtracker.Api.Authorization.Attributes.AllowAnonymous]
        [HttpPatch("{id}/status")]
        public async Task<IActionResult> UpdateTaskStatus(string id, [FromQuery] TaskStatus status, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id, status }, _logger, nameof(UpdateTaskStatus), watch);

                var task = await _taskService.UpdateTaskStatusAsync(loggingProperties, id, status, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = "Task status updated successfully.";
                response.Data = task;
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(UpdateTaskStatus), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(UpdateTaskStatus), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(UpdateTaskStatus), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError, data = response.Data });
        }

        /// <summary>
        /// Toggles task pin status.
        /// </summary>
        [leadtracker.Api.Authorization.Attributes.AllowAnonymous]
        [HttpPatch("{id}/pin")]
        public async Task<IActionResult> TogglePin(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id }, _logger, nameof(TogglePin), watch);

                var task = await _taskService.TogglePinAsync(loggingProperties, id, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = "Task pin updated successfully.";
                response.Data = task;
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
        /// Deletes a task by its ID.
        /// </summary>
        [leadtracker.Api.Authorization.Attributes.AllowAnonymous]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTask(string id, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var loggingProperties = InitializeLoggingProperties();
            var response = new ResponseDto();

            try
            {
                LoggingHelper.LogRequestReceived(loggingProperties, new { id }, _logger, nameof(DeleteTask), watch);

                await _taskService.DeleteTaskAsync(loggingProperties, id, cancellationToken);

                response.StatusCode = (int)HttpStatusCode.OK;
                response.Message = "Task deleted successfully.";
            }
            catch (AppException ex)
            {
                LoggingHelper.HandleAppException(ex, response, ex.StatusCode, loggingProperties, nameof(DeleteTask), _logger);
            }
            catch (Exception ex)
            {
                LoggingHelper.HandleException(ex, response, loggingProperties, nameof(DeleteTask), _logger);
            }
            finally
            {
                LoggingHelper.LogResponseSentAndTime(loggingProperties, _logger, nameof(DeleteTask), watch);
            }

            return StatusCode(response.StatusCode, new { message = response.Message, isError = response.IsError });
        }
    }
}
