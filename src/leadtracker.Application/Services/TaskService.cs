using System.Diagnostics;
using AutoMapper;
using leadtracker.Application.DTOs.Common;
using leadtracker.Application.DTOs.RequestDto;
using leadtracker.Application.DTOs.ResponseDto;
using leadtracker.Application.Interfaces.Repositories;
using leadtracker.Application.Interfaces.Services;
using leadtracker.Application.Logging;
using leadtracker.Domain.Common;
using leadtracker.Domain.Entities;
using leadtracker.Domain.Enums;
using leadtracker.Domain.Exceptions;

namespace leadtracker.Application.Services
{
    using ILogger = Serilog.ILogger;
    using TaskStatus = leadtracker.Domain.Enums.TaskStatus;

    public class TaskService : ITaskService
    {
        private readonly ITaskRepository _taskRepository;
        private readonly IMapper _mapper;
        private readonly ILogger _logger;

        public TaskService(ITaskRepository taskRepository, IMapper mapper, ILoggerProvider loggerProvider)
        {
            _taskRepository = taskRepository;
            _mapper = mapper;
            _logger = loggerProvider.GetLogger<TaskService>();
        }

        public async Task<TaskItem> CreateTaskAsync(LoggingProperties loggingProperties, CreateTaskDto dto, string? userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CreateTaskAsync), watch.ElapsedMilliseconds);

            if (string.IsNullOrWhiteSpace(dto.Title) && string.IsNullOrWhiteSpace(dto.Content) && (dto.Checklist == null || !dto.Checklist.Any()))
            {
                throw AppException.BadRequest("Task must contain at least a title, content, or checklist item.");
            }

            var task = _mapper.Map<TaskItem>(dto);
            task.UserId = userId;
            task.CreatedOn = DateTime.UtcNow;
            task.ModifiedOn = DateTime.UtcNow;
            task.CreatedBy = userId;
            task.ModifiedBy = userId;

            if (task.Status == TaskStatus.Completed)
            {
                task.CompletedAt = DateTime.UtcNow;
            }

            var createdTask = await _taskRepository.CreateAsync(loggingProperties, task, cancellationToken);
            _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(CreateTaskAsync), watch.ElapsedMilliseconds);
            return createdTask;
        }

        public async Task<TaskItem?> GetTaskByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetTaskByIdAsync), watch.ElapsedMilliseconds);

            var task = await _taskRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
            if (task == null)
            {
                throw AppException.NotFound($"Task with ID {id} was not found.");
            }

            _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetTaskByIdAsync), watch.ElapsedMilliseconds);
            return task;
        }

        public async Task<ListResponseDto> GetTasksAsync(LoggingProperties loggingProperties, TaskFilterDto filter, string? userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetTasksAsync), watch.ElapsedMilliseconds);

            var (items, totalCount) = await _taskRepository.GetTasksAsync(loggingProperties, filter, userId, cancellationToken);

            var pageSize = filter.PageSize <= 0 ? 50 : filter.PageSize;
            var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

            _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetTasksAsync), watch.ElapsedMilliseconds);
            return new ListResponseDto
            {
                Items = items,
                TotalCount = totalCount,
                TotalPages = totalPages
            };
        }

        public async Task<TaskDashboardAnalyticsDto> GetDashboardAnalyticsAsync(LoggingProperties loggingProperties, string? userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetDashboardAnalyticsAsync), watch.ElapsedMilliseconds);

            var analytics = await _taskRepository.GetAnalyticsAsync(loggingProperties, userId, cancellationToken);

            _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetDashboardAnalyticsAsync), watch.ElapsedMilliseconds);
            return analytics;
        }

        public async Task<TaskItem> UpdateTaskAsync(LoggingProperties loggingProperties, string id, UpdateTaskDto dto, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(UpdateTaskAsync), watch.ElapsedMilliseconds);

            var task = await _taskRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
            if (task == null)
            {
                throw AppException.NotFound($"Task with ID {id} was not found.");
            }

            var previousStatus = task.Status;
            _mapper.Map(dto, task);

            if (dto.Checklist != null)
            {
                task.Checklist = _mapper.Map<List<ChecklistItem>>(dto.Checklist);
            }

            if (dto.Status.HasValue)
            {
                if (dto.Status.Value == TaskStatus.Completed && previousStatus != TaskStatus.Completed)
                {
                    task.CompletedAt = DateTime.UtcNow;
                }
                else if (dto.Status.Value != TaskStatus.Completed && previousStatus == TaskStatus.Completed)
                {
                    task.CompletedAt = null;
                }
            }

            task.ModifiedOn = DateTime.UtcNow;

            var updatedTask = await _taskRepository.UpdateAsync(loggingProperties, task, cancellationToken);
            _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(UpdateTaskAsync), watch.ElapsedMilliseconds);
            return updatedTask;
        }

        public async Task<TaskItem> UpdateTaskStatusAsync(LoggingProperties loggingProperties, string id, TaskStatus status, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(UpdateTaskStatusAsync), watch.ElapsedMilliseconds);

            var task = await _taskRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
            if (task == null)
            {
                throw AppException.NotFound($"Task with ID {id} was not found.");
            }

            if (status == TaskStatus.Completed && task.Status != TaskStatus.Completed)
            {
                task.CompletedAt = DateTime.UtcNow;
            }
            else if (status != TaskStatus.Completed && task.Status == TaskStatus.Completed)
            {
                task.CompletedAt = null;
            }

            task.Status = status;
            task.ModifiedOn = DateTime.UtcNow;

            var updatedTask = await _taskRepository.UpdateAsync(loggingProperties, task, cancellationToken);
            _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(UpdateTaskStatusAsync), watch.ElapsedMilliseconds);
            return updatedTask;
        }

        public async Task<TaskItem> TogglePinAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(TogglePinAsync), watch.ElapsedMilliseconds);

            var task = await _taskRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
            if (task == null)
            {
                throw AppException.NotFound($"Task with ID {id} was not found.");
            }

            task.IsPinned = !task.IsPinned;
            task.ModifiedOn = DateTime.UtcNow;

            var updatedTask = await _taskRepository.UpdateAsync(loggingProperties, task, cancellationToken);
            _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(TogglePinAsync), watch.ElapsedMilliseconds);
            return updatedTask;
        }

        public async Task DeleteTaskAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(DeleteTaskAsync), watch.ElapsedMilliseconds);

            var deleted = await _taskRepository.DeleteAsync(loggingProperties, id, cancellationToken);
            if (!deleted)
            {
                throw AppException.NotFound($"Task with ID {id} was not found or could not be deleted.");
            }

            _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(DeleteTaskAsync), watch.ElapsedMilliseconds);
        }
    }
}
