using System.Diagnostics;
using System.Text.RegularExpressions;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.DTOs.ResponseDto;
using taskmanager.Application.Interfaces.Repositories;
using taskmanager.Application.Interfaces.Services;
using taskmanager.Application.Logging;
using taskmanager.Domain.Common;
using taskmanager.Domain.Entities;
using taskmanager.Domain.Enums;
using Microsoft.Extensions.Configuration;
using TaskStatus = taskmanager.Domain.Enums.TaskStatus;
using MongoDB.Bson;
using MongoDB.Driver;

namespace taskmanager.Infrastructure.Repositories
{
    using ILogger = Serilog.ILogger;

    public class TaskRepository : BaseRepository<TaskItem>, ITaskRepository
    {
        public override string DbCollectionName => Constants.Collection.Tasks;
        private readonly ILogger _logger;

        public TaskRepository(ILoggerProvider logger, IConfiguration configuration, IMongoClient client) : base(configuration, client)
        {
            _logger = logger.GetLogger<TaskRepository>();
            DefineIndexes();
        }

        protected override void DefineIndexes()
        {
            try
            {
                var indexKeys = Builders<TaskItem>.IndexKeys;

                // 1. Compound B-Tree Index: User list filtering & sorting (UserId + Status + IsPinned + CreatedOn)
                Collection.Indexes.CreateOne(new CreateIndexModel<TaskItem>(
                    indexKeys.Combine(
                        indexKeys.Ascending(t => t.CreatedBy),
                        indexKeys.Ascending(t => t.Status),
                        indexKeys.Descending(t => t.IsPinned),
                        indexKeys.Descending(t => t.CreatedOn)
                    ),
                    new CreateIndexOptions { Name = "task_user_status_pinned_created_idx" }
                ));

                // 2. Compound Text Index: User Search (UserId + Title + Content)
                Collection.Indexes.CreateOne(new CreateIndexModel<TaskItem>(
                    indexKeys.Combine(
                        indexKeys.Ascending(t => t.CreatedBy),
                        indexKeys.Text(t => t.Title),
                        indexKeys.Text(t => t.Content)
                    ),
                    new CreateIndexOptions { Name = "task_user_text_search_idx" }
                ));
            }
            catch
            {
                // Ignore index creation errors if already exists
            }
        }

        public async Task<TaskItem> CreateAsync(LoggingProperties loggingProperties, TaskItem task, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(CreateAsync), watch.ElapsedMilliseconds);

                await Collection.InsertOneAsync(task, cancellationToken: cancellationToken);
                return task;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(CreateAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(CreateAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<TaskResponseDto?> GetByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetByIdAsync), watch.ElapsedMilliseconds);

                var filter = Builders<TaskItem>.Filter.Eq(t => t.Id, id);
                return await Collection.Aggregate()
                    .Match(filter)
                    .Lookup<LabelItem, BsonDocument>(
                        Constants.Collection.Labels,
                        "labels",
                        "_id",
                        "labelDetails"
                    )
                    .Project<TaskResponseDto>(new BsonDocument
                    {
                        { "_id", new BsonDocument("$toString", "$_id") },
                        { "userId", new BsonDocument("$toString", "$createdBy") },
                        { "companyId", new BsonDocument("$toString", "$companyId") },
                        { "title", 1 },
                        { "content", 1 },
                        { "checklist", 1 },
                        { "status", 1 },
                        { "priority", 1 },
                        { "color", 1 },
                        { "labels", "$labelDetails" },
                        { "isPinned", 1 },
                        { "isArchived", 1 },
                        { "reminderDate", 1 },
                        { "completedAt", 1 },
                        { "createdOn", 1 },
                        { "modifiedOn", 1 }
                    })
                    .FirstOrDefaultAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetByIdAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetByIdAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<(List<TaskListDto> Items, long TotalCount)> GetTasksAsync(LoggingProperties loggingProperties, TaskFilterDto filter, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetTasksAsync), watch.ElapsedMilliseconds);

                var combinedFilter = Filter.Task.BuildFilter(loggingProperties, filter);

                var totalCount = await Collection.CountDocumentsAsync(combinedFilter, cancellationToken: cancellationToken);

                var pageIndex = filter.PageIndex <= 0 ? 1 : filter.PageIndex;
                var pageSize = filter.PageSize <= 0 ? 50 : filter.PageSize;

                var sort = Builders<TaskItem>.Sort
                    .Descending(t => t.IsPinned)
                    .Descending(t => t.CreatedOn);

                var items = await Collection.Aggregate()
                    .Match(combinedFilter)
                    .Sort(sort)
                    .Skip((pageIndex - 1) * pageSize)
                    .Limit(pageSize)
                    .Lookup<LabelItem, BsonDocument>(
                        Constants.Collection.Labels,
                        "labels",
                        "_id",
                        "labelDetails"
                    )
                    .Project<TaskListDto>(new BsonDocument
                    {
                        { "_id", new BsonDocument("$toString", "$_id") },
                        { "title", 1 },
                        { "content", 1 },
                        { "checklist", 1 },
                        { "status", 1 },
                        { "priority", 1 },
                        { "color", 1 },
                        { "labels", "$labelDetails" },
                        { "isPinned", 1 },
                        { "isArchived", 1 },
                        { "reminderDate", 1 },
                        { "completedAt", 1 },
                        { "createdOn", 1 },
                        { "modifiedOn", 1 }
                    })
                    .ToListAsync(cancellationToken);

                return (items, totalCount);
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

        public async Task<TaskDashboardAnalyticsDto> GetAnalyticsAsync(LoggingProperties loggingProperties, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetAnalyticsAsync), watch.ElapsedMilliseconds);

                var builder = Builders<TaskItem>.Filter;
                var userFilter = !string.IsNullOrWhiteSpace(loggingProperties.UserID) ? builder.Eq(t => t.CreatedBy, loggingProperties.UserID) : builder.Empty;

                var allTasks = await Collection.Find(userFilter).ToListAsync(cancellationToken);

                var totalTasks = allTasks.Count;
                var completedCount = allTasks.Count(t => t.Status == TaskStatus.Completed);
                var pendingCount = allTasks.Count(t => t.Status == TaskStatus.Pending);
                var inProgressCount = allTasks.Count(t => t.Status == TaskStatus.InProgress);

                var completionRate = totalTasks > 0 ? Math.Round((double)completedCount / totalTasks * 100, 1) : 0;
                var overdueCount = allTasks.Count(t => t.ReminderDate.HasValue && t.ReminderDate.Value < DateTime.UtcNow && t.Status != TaskStatus.Completed);

                var tasksByPriority = allTasks
                    .GroupBy(t => t.Priority.ToString())
                    .ToDictionary(g => g.Key, g => g.Count());

                var tasksByLabel = allTasks
                    .SelectMany(t => t.Labels)
                    .GroupBy(l => l)
                    .ToDictionary(g => g.Key, g => g.Count());

                var now = DateTime.UtcNow.Date;
                var dailyVelocity = new List<DailyVelocityDto>();

                for (int i = 6; i >= 0; i--)
                {
                    var day = now.AddDays(-i);
                    var dayEnd = day.AddDays(1).AddTicks(-1);

                    var completedOnDay = allTasks.Count(t => t.CompletedAt.HasValue && t.CompletedAt.Value >= day && t.CompletedAt.Value <= dayEnd);
                    var createdOnDay = allTasks.Count(t => t.CreatedOn >= day && t.CreatedOn <= dayEnd);

                    dailyVelocity.Add(new DailyVelocityDto
                    {
                        Date = day.ToString("MMM dd"),
                        CompletedCount = completedOnDay,
                        CreatedCount = createdOnDay
                    });
                }

                return new TaskDashboardAnalyticsDto
                {
                    TotalTasks = totalTasks,
                    CompletedTasksCount = completedCount,
                    PendingTasksCount = pendingCount,
                    InProgressTasksCount = inProgressCount,
                    CompletionRatePercentage = completionRate,
                    OverdueTasksCount = overdueCount,
                    TasksByPriority = tasksByPriority,
                    TasksByLabel = tasksByLabel,
                    DailyCompletionVelocity = dailyVelocity
                };
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(GetAnalyticsAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(GetAnalyticsAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<TaskItem> UpdateAsync(LoggingProperties loggingProperties, TaskItem task, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(UpdateAsync), watch.ElapsedMilliseconds);

                var filter = Builders<TaskItem>.Filter.Eq(t => t.Id, task.Id);
                await Collection.ReplaceOneAsync(filter, task, cancellationToken: cancellationToken);
                return task;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(UpdateAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(UpdateAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<bool> DeleteAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(DeleteAsync), watch.ElapsedMilliseconds);

                var filter = Builders<TaskItem>.Filter.Eq(t => t.Id, id);
                var result = await Collection.DeleteOneAsync(filter, cancellationToken);
                return result.DeletedCount > 0;
            }
            catch (Exception ex)
            {
                _logger.Enrich(loggingProperties).Error(LogMessages.ErrorOccurred, nameof(DeleteAsync), ex.Message);
                throw;
            }
            finally
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionEnd, nameof(DeleteAsync), watch.ElapsedMilliseconds);
            }
        }

        public async Task<long> RemoveLabelFromTasksAsync(LoggingProperties loggingProperties, string labelId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(RemoveLabelFromTasksAsync), watch.ElapsedMilliseconds);

                var filter = Builders<TaskItem>.Filter.AnyEq(t => t.Labels, labelId);
                var update = Builders<TaskItem>.Update.Pull(t => t.Labels, labelId);

                var result = await Collection.UpdateManyAsync(filter, update, cancellationToken: cancellationToken);

                return result.ModifiedCount;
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

