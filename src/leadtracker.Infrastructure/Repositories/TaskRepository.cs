using System.Diagnostics;
using System.Text.RegularExpressions;
using leadtracker.Application.DTOs.Common;
using leadtracker.Application.DTOs.RequestDto;
using leadtracker.Application.DTOs.ResponseDto;
using leadtracker.Application.Interfaces.Repositories;
using leadtracker.Application.Interfaces.Services;
using leadtracker.Application.Logging;
using leadtracker.Domain.Common;
using leadtracker.Domain.Entities;
using leadtracker.Domain.Enums;
using Microsoft.Extensions.Configuration;
using TaskStatus = leadtracker.Domain.Enums.TaskStatus;
using MongoDB.Bson;
using MongoDB.Driver;

namespace leadtracker.Infrastructure.Repositories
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
                Collection.Indexes.CreateOne(new CreateIndexModel<TaskItem>(indexKeys.Ascending(t => t.UserId)));
                Collection.Indexes.CreateOne(new CreateIndexModel<TaskItem>(indexKeys.Ascending(t => t.Status)));
                Collection.Indexes.CreateOne(new CreateIndexModel<TaskItem>(indexKeys.Ascending(t => t.IsPinned)));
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

        public async Task<TaskItem?> GetByIdAsync(LoggingProperties loggingProperties, string id, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetByIdAsync), watch.ElapsedMilliseconds);

                var filter = Builders<TaskItem>.Filter.Eq(t => t.Id, id);
                return await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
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

        public async Task<(List<TaskItem> Items, long TotalCount)> GetTasksAsync(LoggingProperties loggingProperties, TaskFilterDto filter, string? userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetTasksAsync), watch.ElapsedMilliseconds);

                var builder = Builders<TaskItem>.Filter;
                var filters = new List<FilterDefinition<TaskItem>>();

                if (!string.IsNullOrWhiteSpace(userId))
                {
                    filters.Add(builder.Eq(t => t.UserId, userId));
                }

                if (filter.Status.HasValue)
                {
                    filters.Add(builder.Eq(t => t.Status, filter.Status.Value));
                }

                if (filter.Priority.HasValue)
                {
                    filters.Add(builder.Eq(t => t.Priority, filter.Priority.Value));
                }

                if (filter.IsPinned.HasValue)
                {
                    filters.Add(builder.Eq(t => t.IsPinned, filter.IsPinned.Value));
                }

                if (filter.IsArchived.HasValue)
                {
                    filters.Add(builder.Eq(t => t.IsArchived, filter.IsArchived.Value));
                }

                if (!string.IsNullOrWhiteSpace(filter.Label))
                {
                    filters.Add(builder.AnyEq(t => t.Labels, filter.Label));
                }

                if (!string.IsNullOrWhiteSpace(filter.SearchQuery))
                {
                    var regex = new BsonRegularExpression(Regex.Escape(filter.SearchQuery), "i");
                    var titleFilter = builder.Regex(t => t.Title, regex);
                    var contentFilter = builder.Regex(t => t.Content, regex);
                    filters.Add(builder.Or(titleFilter, contentFilter));
                }

                var combinedFilter = filters.Any() ? builder.And(filters) : builder.Empty;

                var totalCount = await Collection.CountDocumentsAsync(combinedFilter, cancellationToken: cancellationToken);

                var pageIndex = filter.PageIndex <= 0 ? 1 : filter.PageIndex;
                var pageSize = filter.PageSize <= 0 ? 50 : filter.PageSize;

                var sort = Builders<TaskItem>.Sort
                    .Descending(t => t.IsPinned)
                    .Descending(t => t.CreatedOn);

                var items = await Collection.Find(combinedFilter)
                    .Sort(sort)
                    .Skip((pageIndex - 1) * pageSize)
                    .Limit(pageSize)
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

        public async Task<TaskDashboardAnalyticsDto> GetAnalyticsAsync(LoggingProperties loggingProperties, string? userId, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetAnalyticsAsync), watch.ElapsedMilliseconds);

                var builder = Builders<TaskItem>.Filter;
                var userFilter = !string.IsNullOrWhiteSpace(userId) ? builder.Eq(t => t.UserId, userId) : builder.Empty;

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
    }
}
