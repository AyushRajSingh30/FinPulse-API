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

                var sort = Builders<TaskItem>.Sort
                    .Descending(t => t.IsPinned)
                    .Descending(t => t.CreatedOn);

                var items = await Collection.Aggregate()
                    .Match(combinedFilter)
                    .Sort(sort)
                    .Skip((filter.PageIndex - 1) * filter.PageSize)
                    .Limit(filter.PageSize)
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

        public async Task<TaskDashboardAnalyticsDto> GetAnalyticsAsync(LoggingProperties loggingProperties, DateRangeConfigDto dateRangeConfig, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetAnalyticsAsync), watch.ElapsedMilliseconds);

                var nowUtc = dateRangeConfig.NowUtc;
                var startDateUtc = dateRangeConfig.StartDateUtc;
                var endDateUtc = dateRangeConfig.EndDateUtc;
                var dateGroupingFormat = dateRangeConfig.DateGroupingFormat;

                var bucketList = new BsonArray();
                foreach (var bucket in dateRangeConfig.Buckets)
                {
                    bucketList.Add(new BsonDocument
                    {
                        { "dateKey", bucket.DateKey },
                        { "displayDate", bucket.DisplayDate }
                    });
                }

                var userFilter = BuildAnalyticsFilter(loggingProperties, startDateUtc, endDateUtc);

                var facetStage = new BsonDocument("$facet", new BsonDocument
                {
                    { "summary", BuildSummaryFacet(nowUtc) },
                    { "labels", BuildLabelsFacet() },
                    { "createdVelocity", BuildVelocityFacet("createdOn", null, startDateUtc, endDateUtc, dateGroupingFormat) },
                    { "completedVelocity", BuildVelocityFacet("completedAt", "completedVelocity", startDateUtc, endDateUtc, dateGroupingFormat) }
                });

                var projectStage = BuildProjectionStage(bucketList);

                var result = await Collection.Aggregate()
                    .Match(userFilter)
                    .AppendStage<BsonDocument>(facetStage)
                    .AppendStage<TaskDashboardAnalyticsDto>(projectStage)
                    .FirstOrDefaultAsync(cancellationToken);

                return result ?? new TaskDashboardAnalyticsDto();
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

        #region Analytics Pipeline Helpers

        // ── Reusable status/priority value arrays (handles int, string, enum-name variants stored in MongoDB) ──

        private static readonly BsonArray CompletedStatusValues = new()
            { (int)TaskStatus.Completed, 3, nameof(TaskStatus.Completed), "Completed", "completed", "3" };

        private static readonly BsonArray PendingStatusValues = new()
            { (int)TaskStatus.Pending, 1, 0, nameof(TaskStatus.Pending), "Pending", "pending", "1", "0" };

        private static readonly BsonArray InProgressStatusValues = new()
            { (int)TaskStatus.InProgress, 2, nameof(TaskStatus.InProgress), "InProgress", "inProgress", "in_progress", "In Progress", "2" };

        private static readonly BsonArray LowPriorityValues = new()
            { (int)TaskPriority.Low, 1, 0, nameof(TaskPriority.Low), "Low", "low", "1", "0" };

        private static readonly BsonArray MediumPriorityValues = new()
            { (int)TaskPriority.Medium, 2, nameof(TaskPriority.Medium), "Medium", "medium", "2" };

        private static readonly BsonArray HighPriorityValues = new()
            { (int)TaskPriority.High, 3, nameof(TaskPriority.High), "High", "high", "3" };

        private static readonly BsonArray UrgentPriorityValues = new()
            { (int)TaskPriority.Urgent, 4, nameof(TaskPriority.Urgent), "Urgent", "urgent", "4" };

        /// <summary>
        /// MongoDB expression: coerce a field to Date (handles date, string, or null).
        /// Returns a $cond expression that checks $type and uses $dateFromString for strings.
        /// </summary>
        private static BsonDocument CoerceToDate(string fieldRef)
        {
            return new BsonDocument("$cond", new BsonArray
            {
                new BsonDocument("$eq", new BsonArray { new BsonDocument("$type", fieldRef), "date" }),
                fieldRef,
                new BsonDocument("$cond", new BsonArray
                {
                    new BsonDocument("$eq", new BsonArray { new BsonDocument("$type", fieldRef), "string" }),
                    new BsonDocument("$dateFromString", new BsonDocument
                    {
                        { "dateString", fieldRef },
                        { "onError", BsonNull.Value }
                    }),
                    BsonNull.Value
                })
            });
        }

        /// <summary>
        /// Builds a conditional count expression: $sum { $cond: [ { $in: [$field, values] }, 1, 0 ] }
        /// </summary>
        private static BsonDocument ConditionalCount(string fieldRef, BsonArray matchValues)
        {
            return new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray
            {
                new BsonDocument("$in", new BsonArray { fieldRef, matchValues }), 1, 0
            }));
        }

        /// <summary>
        /// Builds the combined MongoDB filter for analytics: user scope, company scope, non-archived, and date window.
        /// </summary>
        private static FilterDefinition<TaskItem> BuildAnalyticsFilter(LoggingProperties loggingProperties, DateTime startDateUtc, DateTime endDateUtc)
        {
            var fb = Builders<TaskItem>.Filter;
            var filters = new List<FilterDefinition<TaskItem>>();

            if (!string.IsNullOrWhiteSpace(loggingProperties.UserID))
                filters.Add(fb.Eq(t => t.CreatedBy, loggingProperties.UserID));

            if (!string.IsNullOrWhiteSpace(loggingProperties.CompanyId))
                filters.Add(fb.Eq(t => t.CompanyId, loggingProperties.CompanyId));

            filters.Add(fb.Ne(t => t.IsArchived, true));

            // Scope all dashboard data (KPIs, labels, velocity) to the selected day, month, or year window
            var dateScopeFilter = fb.Or(
                fb.And(fb.Gte(t => t.CreatedOn, startDateUtc), fb.Lte(t => t.CreatedOn, endDateUtc)),
                fb.And(fb.Ne(t => t.CompletedAt, null), fb.Gte(t => t.CompletedAt, startDateUtc), fb.Lte(t => t.CompletedAt, endDateUtc)),
                fb.And(fb.Eq(t => t.Status, TaskStatus.Completed), fb.Gte(t => t.ModifiedOn, startDateUtc), fb.Lte(t => t.ModifiedOn, endDateUtc))
            );
            filters.Add(dateScopeFilter);

            return filters.Count > 0 ? fb.And(filters) : fb.Empty;
        }

        /// <summary>
        /// Builds the "summary" facet: $group stage computing status counts, priority counts, and overdue count.
        /// </summary>
        private static BsonArray BuildSummaryFacet(DateTime nowUtc)
        {
            return new BsonArray
            {
                new BsonDocument("$group", new BsonDocument
                {
                    { "_id", BsonNull.Value },
                    { "totalTasks", new BsonDocument("$sum", 1) },
                    { "completedTasksCount", ConditionalCount("$status", CompletedStatusValues) },
                    { "pendingTasksCount", ConditionalCount("$status", PendingStatusValues) },
                    { "inProgressTasksCount", ConditionalCount("$status", InProgressStatusValues) },
                    { "overdueTasksCount", new BsonDocument("$sum", new BsonDocument("$let", new BsonDocument
                        {
                            { "vars", new BsonDocument("remDate", CoerceToDate("$reminderDate")) },
                            { "in", new BsonDocument("$cond", new BsonArray
                                {
                                    new BsonDocument("$and", new BsonArray
                                    {
                                        new BsonDocument("$ne", new BsonArray { "$$remDate", BsonNull.Value }),
                                        new BsonDocument("$lt", new BsonArray { "$$remDate", nowUtc }),
                                        new BsonDocument("$not", new BsonArray
                                        {
                                            new BsonDocument("$in", new BsonArray { "$status", CompletedStatusValues })
                                        })
                                    }),
                                    1, 0
                                })
                            }
                        }))
                    },
                    { "lowPriorityCount", ConditionalCount("$priority", LowPriorityValues) },
                    { "mediumPriorityCount", ConditionalCount("$priority", MediumPriorityValues) },
                    { "highPriorityCount", ConditionalCount("$priority", HighPriorityValues) },
                    { "urgentPriorityCount", ConditionalCount("$priority", UrgentPriorityValues) }
                })
            };
        }

        /// <summary>
        /// Builds the "labels" facet: unwinds labels, looks up label names, groups by name, and projects as key-value pairs.
        /// </summary>
        private static BsonArray BuildLabelsFacet()
        {
            return new BsonArray
            {
                new BsonDocument("$match", new BsonDocument("labels.0", new BsonDocument("$exists", true))),
                new BsonDocument("$unwind", "$labels"),
                new BsonDocument("$lookup", new BsonDocument
                {
                    { "from", Constants.Collection.Labels },
                    { "let", new BsonDocument("taskLabel", "$labels") },
                    { "pipeline", new BsonArray
                        {
                            new BsonDocument("$match", new BsonDocument("$expr", new BsonDocument("$or", new BsonArray
                            {
                                new BsonDocument("$eq", new BsonArray { "$_id", "$$taskLabel" }),
                                new BsonDocument("$eq", new BsonArray { "$name", "$$taskLabel" })
                            })))
                        }
                    },
                    { "as", "matchedLabel" }
                }),
                new BsonDocument("$project", new BsonDocument
                {
                    { "labelName", new BsonDocument("$cond", new BsonArray
                        {
                            new BsonDocument("$gt", new BsonArray { new BsonDocument("$size", "$matchedLabel"), 0 }),
                            new BsonDocument("$arrayElemAt", new BsonArray { "$matchedLabel.name", 0 }),
                            new BsonDocument("$cond", new BsonArray
                            {
                                new BsonDocument("$eq", new BsonArray { new BsonDocument("$type", "$labels"), "string" }),
                                "$labels",
                                BsonNull.Value
                            })
                        })
                    }
                }),
                new BsonDocument("$group", new BsonDocument
                {
                    { "_id", "$labelName" },
                    { "count", new BsonDocument("$sum", 1) }
                }),
                new BsonDocument("$match", new BsonDocument
                {
                    { "_id", new BsonDocument("$nin", new BsonArray { BsonNull.Value, "" }) }
                }),
                new BsonDocument("$project", new BsonDocument
                {
                    { "_id", 0 },
                    { "k", "$_id" },
                    { "v", "$count" }
                })
            };
        }

        /// <summary>
        /// Builds a velocity facet (reused for both "createdVelocity" and "completedVelocity").
        /// For created velocity, pass sourceField="createdOn" and facetType=null.
        /// For completed velocity, pass sourceField="completedAt" and facetType="completedVelocity".
        /// </summary>
        private static BsonArray BuildVelocityFacet(string sourceField, string? facetType, DateTime startDateUtc, DateTime endDateUtc, string dateGroupingFormat)
        {
            var pipeline = new BsonArray();
            string effectiveDateField;

            if (facetType == "completedVelocity")
            {
                // Step 1: Resolve raw completed date (completedAt, or modifiedOn/createdOn if status is Completed)
                pipeline.Add(new BsonDocument("$project", new BsonDocument
                {
                    { "rawCompletedDate", new BsonDocument("$cond", new BsonArray
                        {
                            new BsonDocument("$ne", new BsonArray { "$completedAt", BsonNull.Value }),
                            "$completedAt",
                            new BsonDocument("$cond", new BsonArray
                            {
                                new BsonDocument("$in", new BsonArray { "$status", CompletedStatusValues }),
                                new BsonDocument("$ifNull", new BsonArray { "$modifiedOn", "$createdOn" }),
                                BsonNull.Value
                            })
                        })
                    }
                }));

                // Step 2: Coerce raw date to actual Date type
                pipeline.Add(new BsonDocument("$project", new BsonDocument
                {
                    { "effectiveCompletedAt", CoerceToDate("$rawCompletedDate") }
                }));

                effectiveDateField = "effectiveCompletedAt";
            }
            else
            {
                // Step 1: Coerce createdOn to Date type
                pipeline.Add(new BsonDocument("$project", new BsonDocument
                {
                    { "effectiveCreatedOn", CoerceToDate($"${sourceField}") }
                }));

                effectiveDateField = "effectiveCreatedOn";
            }

            // Filter to date range
            pipeline.Add(new BsonDocument("$match", new BsonDocument
            {
                { effectiveDateField, new BsonDocument
                    {
                        { "$ne", BsonNull.Value },
                        { "$gte", startDateUtc },
                        { "$lte", endDateUtc }
                    }
                }
            }));

            // Group by date bucket
            pipeline.Add(new BsonDocument("$group", new BsonDocument
            {
                { "_id", new BsonDocument("$dateToString", new BsonDocument
                    {
                        { "format", dateGroupingFormat },
                        { "date", $"${effectiveDateField}" }
                    })
                },
                { "count", new BsonDocument("$sum", 1) }
            }));

            return pipeline;
        }

        /// <summary>
        /// Builds the final $project stage: extracts summary fields, computes completion rate, maps velocity buckets.
        /// </summary>
        private static BsonDocument BuildProjectionStage(BsonArray bucketList)
        {
            return new BsonDocument("$project", new BsonDocument
            {
                { "_id", 0 },
                { "totalTasks", SummaryField("totalTasks") },
                { "completedTasksCount", SummaryField("completedTasksCount") },
                { "pendingTasksCount", SummaryField("pendingTasksCount") },
                { "inProgressTasksCount", SummaryField("inProgressTasksCount") },
                { "overdueTasksCount", SummaryField("overdueTasksCount") },
                { "completionRatePercentage", new BsonDocument("$cond", new BsonArray
                    {
                        new BsonDocument("$gt", new BsonArray { SummaryField("totalTasks"), 0 }),
                        new BsonDocument("$round", new BsonArray
                        {
                            new BsonDocument("$multiply", new BsonArray
                            {
                                new BsonDocument("$divide", new BsonArray
                                {
                                    SummaryField("completedTasksCount"),
                                    new BsonDocument("$ifNull", new BsonArray { new BsonDocument("$arrayElemAt", new BsonArray { "$summary.totalTasks", 0 }), 1 })
                                }),
                                100
                            }),
                            1
                        }),
                        0.0
                    })
                },
                { "tasksByPriority", new BsonDocument
                    {
                        { nameof(TaskPriority.Low), SummaryField("lowPriorityCount") },
                        { nameof(TaskPriority.Medium), SummaryField("mediumPriorityCount") },
                        { nameof(TaskPriority.High), SummaryField("highPriorityCount") },
                        { nameof(TaskPriority.Urgent), SummaryField("urgentPriorityCount") }
                    }
                },
                { "tasksByLabel", new BsonDocument("$arrayToObject", new BsonDocument("$ifNull", new BsonArray { "$labels", new BsonArray() })) },
                { "dailyCompletionVelocity", BuildVelocityMapProjection(bucketList) }
            });
        }

        /// <summary>
        /// Shorthand: $ifNull [ $arrayElemAt [ "$summary.{field}", 0 ], 0 ]
        /// </summary>
        private static BsonDocument SummaryField(string field)
        {
            return new BsonDocument("$ifNull", new BsonArray
            {
                new BsonDocument("$arrayElemAt", new BsonArray { $"$summary.{field}", 0 }),
                0
            });
        }

        /// <summary>
        /// Builds the $map expression that joins velocity facet results with display buckets.
        /// </summary>
        private static BsonDocument BuildVelocityMapProjection(BsonArray bucketList)
        {
            return new BsonDocument("$map", new BsonDocument
            {
                { "input", bucketList },
                { "as", "day" },
                { "in", new BsonDocument
                    {
                        { "date", "$$day.displayDate" },
                        { "createdCount", VelocityLookup("createdVelocity", "c") },
                        { "completedCount", VelocityLookup("completedVelocity", "cmp") }
                    }
                }
            });
        }

        /// <summary>
        /// Builds a $let/$filter expression to look up a count from a velocity facet array by dateKey.
        /// </summary>
        private static BsonDocument VelocityLookup(string velocityField, string alias)
        {
            return new BsonDocument("$let", new BsonDocument
            {
                { "vars", new BsonDocument("matched", new BsonDocument("$filter", new BsonDocument
                    {
                        { "input", new BsonDocument("$ifNull", new BsonArray { $"${velocityField}", new BsonArray() }) },
                        { "as", alias },
                        { "cond", new BsonDocument("$eq", new BsonArray { $"$${alias}._id", "$$day.dateKey" }) }
                    }))
                },
                { "in", new BsonDocument("$ifNull", new BsonArray { new BsonDocument("$arrayElemAt", new BsonArray { "$$matched.count", 0 }), 0 }) }
            });
        }

        #endregion
    }
}
