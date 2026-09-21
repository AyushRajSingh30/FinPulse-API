using System.Diagnostics;
using AutoMapper;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Entities;
using taskmanager.Domain.Enums;
using taskmanager.Domain.Exceptions;

namespace taskmanager.Application.Services
{
    using ILogger = Serilog.ILogger;
    using TaskStatus = taskmanager.Domain.Enums.TaskStatus;

    public class TaskService : ITaskService
    {
        private readonly ITaskRepository _taskRepository;
        private readonly ITimelineService _timelineService;
        private readonly IMapper _mapper;
        private readonly ILogger _logger;

        public TaskService(ITaskRepository taskRepository, ITimelineService timelineService, IMapper mapper, ILoggerProvider loggerProvider)
        {
            _taskRepository = taskRepository;
            _timelineService = timelineService;
            _mapper = mapper;
            _logger = loggerProvider.GetLogger<TaskService>();
        }

        public async Task<TaskResponseDto> CreateTaskAsync(LoggingProperties loggingProperties, CreateTaskDto dto, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CreateTaskAsync), watch.ElapsedMilliseconds);

                if (string.IsNullOrWhiteSpace(dto.Title) && string.IsNullOrWhiteSpace(dto.Content) && (dto.Checklist == null || !dto.Checklist.Any()))
                {
                    throw AppException.BadRequest("Task must contain at least a title, content, or checklist item.");
                }

                var task = _mapper.Map<TaskItem>(dto);
                task.CompanyId = loggingProperties.CompanyId;
                task.CreatedOn = DateTime.UtcNow;
                task.ModifiedOn = DateTime.UtcNow;
                task.CreatedBy = loggingProperties.UserID;
                task.ModifiedBy = loggingProperties.UserID;

                if (task.Status == TaskStatus.Completed)
                {
                    task.CompletedAt = DateTime.UtcNow;
                }

                var createdTask = await _taskRepository.CreateAsync(loggingProperties, task, cancellationToken);

                try
                {
                    await _timelineService.RecordActivityAsync(loggingProperties, new CreateTimelineEventDto
                    {
                        EntityType = EntityType.Task,
                        EntityId = createdTask.Id,
                        EntityName = string.IsNullOrWhiteSpace(createdTask.Title) ? "Untitled Task" : createdTask.Title,
                        Action = TimelineAction.Created,
                        Title = "Task Created",
                        Description = $"Created task '{createdTask.Title}'",
                        PerformedByUserId = loggingProperties.UserID,
                        CompanyId = loggingProperties.CompanyId
                    }, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.Enrich(loggingProperties).Warning("Failed to record timeline activity for CreateTaskAsync: {Message}", ex.Message);
                }

                var result = await _taskRepository.GetByIdAsync(loggingProperties, createdTask.Id, cancellationToken);
                return result ?? _mapper.Map<TaskResponseDto>(createdTask);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(CreateTaskAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(CreateTaskAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<TaskResponseDto?> GetTaskByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetTaskByIdAsync), watch.ElapsedMilliseconds);

                var task = await _taskRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
                if (task == null)
                {
                    throw AppException.NotFound($"Task with ID {id} was not found.");
                }

                return task;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetTaskByIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetTaskByIdAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<ListResponseDto> GetTasksAsync(LoggingProperties loggingProperties, TaskFilterDto filter, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetTasksAsync), watch.ElapsedMilliseconds);

                var (items, totalCount) = await _taskRepository.GetTasksAsync(loggingProperties, filter, cancellationToken);

                int totalPages = filter.PageSize > 0
                    ? (int)Math.Ceiling((double)totalCount / filter.PageSize)
                    : 0;

                return new ListResponseDto
                {
                    Items = items,
                    TotalCount = totalCount,
                    TotalPages = totalPages
                };
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetTasksAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetTasksAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<TaskDashboardAnalyticsDto> GetDashboardAnalyticsAsync(LoggingProperties loggingProperties, DateRangeConfigDto dateRangeConfig, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetDashboardAnalyticsAsync), watch.ElapsedMilliseconds);

                var analytics = await _taskRepository.GetAnalyticsAsync(loggingProperties, dateRangeConfig, cancellationToken);

                return analytics;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetDashboardAnalyticsAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetDashboardAnalyticsAsync), watch.ElapsedMilliseconds);
            }
        }


        public async Task<TaskResponseDto> UpdateTaskAsync(LoggingProperties loggingProperties, string id, UpdateTaskDto dto, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(UpdateTaskAsync), watch.ElapsedMilliseconds);

                var existingTask = await _taskRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
                if (existingTask == null)
                {
                    throw AppException.NotFound(string.Format(AppMessage.TaskNotFoundFormat, id));
                }

                var task = _mapper.Map<TaskItem>(existingTask);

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

                try
                {
                    bool isDeleted = updatedTask.IsArchived;
                    await _timelineService.RecordActivityAsync(loggingProperties, new CreateTimelineEventDto
                    {
                        EntityType = EntityType.Task,
                        EntityId = updatedTask.Id,
                        EntityName = string.IsNullOrWhiteSpace(updatedTask.Title) ? "Untitled Task" : updatedTask.Title,
                        Action = isDeleted ? TimelineAction.Deleted : TimelineAction.Updated,
                        Title = isDeleted ? "Task Deleted" : "Task Updated",
                        Description = isDeleted ? $"Deleted task '{updatedTask.Title}'" : $"Updated task '{updatedTask.Title}'",
                        PerformedByUserId = loggingProperties.UserID,
                        CompanyId = loggingProperties.CompanyId
                    }, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.Enrich(loggingProperties).Warning("Failed to record timeline activity for UpdateTaskAsync: {Message}", ex.Message);
                }

                var result = await _taskRepository.GetByIdAsync(loggingProperties, updatedTask.Id, cancellationToken);
                return result ?? _mapper.Map<TaskResponseDto>(updatedTask);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(UpdateTaskAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(UpdateTaskAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<TaskResponseDto> UpdateTaskStatusAsync(LoggingProperties loggingProperties, string id, TaskStatus status, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(UpdateTaskStatusAsync), watch.ElapsedMilliseconds);

                var existingTask = await _taskRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
                if (existingTask == null)
                {
                    throw AppException.NotFound(string.Format(AppMessage.TaskNotFoundFormat, id));
                }

                var task = _mapper.Map<TaskItem>(existingTask);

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

                try
                {
                    await _timelineService.RecordActivityAsync(loggingProperties, new CreateTimelineEventDto
                    {
                        EntityType = EntityType.Task,
                        EntityId = updatedTask.Id,
                        EntityName = string.IsNullOrWhiteSpace(updatedTask.Title) ? "Untitled Task" : updatedTask.Title,
                        Action = TimelineAction.StatusChanged,
                        Title = "Task Status Changed",
                        Description = $"Changed status of task '{updatedTask.Title}' to {status}",
                        PerformedByUserId = loggingProperties.UserID,
                        CompanyId = loggingProperties.CompanyId
                    }, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.Enrich(loggingProperties).Warning("Failed to record timeline activity for UpdateTaskStatusAsync: {Message}", ex.Message);
                }

                var result = await _taskRepository.GetByIdAsync(loggingProperties, updatedTask.Id, cancellationToken);
                return result ?? _mapper.Map<TaskResponseDto>(updatedTask);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(UpdateTaskStatusAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(UpdateTaskStatusAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<TaskResponseDto> TogglePinAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(TogglePinAsync), watch.ElapsedMilliseconds);

                var existingTask = await _taskRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
                if (existingTask == null)
                {
                    throw AppException.NotFound(string.Format(AppMessage.TaskNotFoundFormat, id));
                }

                var task = _mapper.Map<TaskItem>(existingTask);

                task.IsPinned = !task.IsPinned;
                task.ModifiedOn = DateTime.UtcNow;

                var updatedTask = await _taskRepository.UpdateAsync(loggingProperties, task, cancellationToken);

                try
                {
                    await _timelineService.RecordActivityAsync(loggingProperties, new CreateTimelineEventDto
                    {
                        EntityType = EntityType.Task,
                        EntityId = updatedTask.Id,
                        EntityName = string.IsNullOrWhiteSpace(updatedTask.Title) ? "Untitled Task" : updatedTask.Title,
                        Action = TimelineAction.Pinned,
                        Title = updatedTask.IsPinned ? "Task Pinned" : "Task Unpinned",
                        Description = $"{(updatedTask.IsPinned ? "Pinned" : "Unpinned")} task '{updatedTask.Title}'",
                        PerformedByUserId = loggingProperties.UserID,
                        CompanyId = loggingProperties.CompanyId
                    }, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.Enrich(loggingProperties).Warning("Failed to record timeline activity for TogglePinAsync: {Message}", ex.Message);
                }

                var result = await _taskRepository.GetByIdAsync(loggingProperties, updatedTask.Id, cancellationToken);
                return result ?? _mapper.Map<TaskResponseDto>(updatedTask);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(TogglePinAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(TogglePinAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task DeleteTaskAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                var existingTask = await _taskRepository.GetByIdAsync(loggingProperties, id, cancellationToken);
                if (existingTask == null)
                {
                    throw AppException.NotFound(string.Format(AppMessage.TaskNotFoundFormat, id));
                }

                var taskTitle = string.IsNullOrWhiteSpace(existingTask.Title) ? "Untitled Task" : existingTask.Title;
                await _taskRepository.DeleteAsync(loggingProperties, id, cancellationToken);

                try
                {
                    await _timelineService.RecordActivityAsync(loggingProperties, new CreateTimelineEventDto
                    {
                        EntityType = EntityType.Task,
                        EntityId = id,
                        EntityName = taskTitle,
                        Action = TimelineAction.Deleted,
                        Title = "Task Deleted",
                        Description = $"Deleted task '{taskTitle}'",
                        PerformedByUserId = loggingProperties.UserID,
                        CompanyId = loggingProperties.CompanyId
                    }, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.Enrich(loggingProperties).Warning("Failed to record timeline activity for DeleteTaskAsync: {Message}", ex.Message);
                }
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(DeleteTaskAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(DeleteTaskAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<long> RemoveLabelFromTasksAsync(LoggingProperties loggingProperties, string labelId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(RemoveLabelFromTasksAsync), watch.ElapsedMilliseconds);

                return await _taskRepository.RemoveLabelFromTasksAsync(loggingProperties, labelId, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(RemoveLabelFromTasksAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(RemoveLabelFromTasksAsync), watch.ElapsedMilliseconds);
            }
        }
    }
}
