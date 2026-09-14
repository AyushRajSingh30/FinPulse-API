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

        public async Task<TaskDashboardAnalyticsDto> GetAnalyticsAsync(LoggingProperties loggingProperties, DashboardFilterDto? filter = null, CancellationToken cancellationToken = default)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                _logger.Enrich(loggingProperties).Debug(LogMessages.MethodExecutionStart, nameof(GetAnalyticsAsync), watch.ElapsedMilliseconds);

                var nowUtc = DateTime.UtcNow;
                DateTime startDateUtc;
                DateTime endDateUtc;
                string dateGroupingFormat;
                var bucketList = new BsonArray();

                if (filter?.Year.HasValue == true && !filter.Month.HasValue)
                {
                    // Year-wise report: e.g. 2026, 2025 -> 12 monthly intervals
                    int year = filter.Year.Value;
                    startDateUtc = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                    endDateUtc = new DateTime(year, 12, 31, 23, 59, 59, 999, DateTimeKind.Utc);
                    dateGroupingFormat = "%Y-%m";

                    for (int m = 1; m <= 12; m++)
                    {
                        var monthDate = new DateTime(year, m, 1);
                        bucketList.Add(new BsonDocument
                        {
                            { "dateKey", monthDate.ToString("yyyy-MM") },
                            { "displayDate", monthDate.ToString("MMM") }
                        });
                    }
                }
                else if (filter?.Month.HasValue == true)
                {
                    // Month-and-Year report: e.g. Month = 8, Year = 2026 (defaults to current year if year not specified)
                    int year = filter.Year ?? nowUtc.Year;
                    int month = Math.Clamp(filter.Month.Value, 1, 12);
                    int daysInMonth = DateTime.DaysInMonth(year, month);

                    startDateUtc = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
                    endDateUtc = new DateTime(year, month, daysInMonth, 23, 59, 59, 999, DateTimeKind.Utc);
                    dateGroupingFormat = "%Y-%m-%d";

                    for (int d = 1; d <= daysInMonth; d++)
                    {
                        var dayDate = new DateTime(year, month, d);
                        bucketList.Add(new BsonDocument
                        {
                            { "dateKey", dayDate.ToString("yyyy-MM-dd") },
                            { "displayDate", dayDate.ToString("MMM dd") }
                        });
                    }
                }
                else if (filter != null && filter.Days == 365)
                {
                    // 365-day report: 12 rolling months
                    endDateUtc = nowUtc.Date.AddDays(1).AddTicks(-1);
                    startDateUtc = nowUtc.Date.AddDays(-364);
                    dateGroupingFormat = "%Y-%m";

                    for (int i = 11; i >= 0; i--)
                    {
                        var mDate = nowUtc.AddMonths(-i);
                        bucketList.Add(new BsonDocument
                        {
                            { "dateKey", mDate.ToString("yyyy-MM") },
                            { "displayDate", mDate.ToString("MMM") }
                        });
                    }
                }
                else
                {
                    // Day presets: 7, 30, 90 (default to 7)
                    int days = (filter != null && filter.Days > 0) ? filter.Days : 7;
                    endDateUtc = nowUtc.Date.AddDays(1).AddTicks(-1);
                    startDateUtc = nowUtc.Date.AddDays(-(days - 1));
                    dateGroupingFormat = "%Y-%m-%d";

                    for (int i = days - 1; i >= 0; i--)
                    {
                        var day = nowUtc.Date.AddDays(-i);
                        bucketList.Add(new BsonDocument
                        {
                            { "dateKey", day.ToString("yyyy-MM-dd") },
                            { "displayDate", day.ToString("MMM dd") }
                        });
                    }
                }

                var filterBuilder = Builders<TaskItem>.Filter;
                var filterList = new List<FilterDefinition<TaskItem>>();

                if (!string.IsNullOrWhiteSpace(loggingProperties.UserID))
                {
                    filterList.Add(filterBuilder.Eq(t => t.CreatedBy, loggingProperties.UserID));
                }

                if (!string.IsNullOrWhiteSpace(loggingProperties.CompanyId))
                {
                    filterList.Add(filterBuilder.Eq(t => t.CompanyId, loggingProperties.CompanyId));
                }

                filterList.Add(filterBuilder.Ne(t => t.IsArchived, true));

                // Scope all dashboard data (KPIs, labels, velocity) to the selected day, month, or year window
                var dateScopeFilter = filterBuilder.Or(
                    filterBuilder.And(filterBuilder.Gte(t => t.CreatedOn, startDateUtc), filterBuilder.Lte(t => t.CreatedOn, endDateUtc)),
                    filterBuilder.And(filterBuilder.Ne(t => t.CompletedAt, null), filterBuilder.Gte(t => t.CompletedAt, startDateUtc), filterBuilder.Lte(t => t.CompletedAt, endDateUtc)),
                    filterBuilder.And(filterBuilder.Eq(t => t.Status, TaskStatus.Completed), filterBuilder.Gte(t => t.ModifiedOn, startDateUtc), filterBuilder.Lte(t => t.ModifiedOn, endDateUtc))
                );
                filterList.Add(dateScopeFilter);

                var userFilter = filterList.Count > 0 ? filterBuilder.And(filterList) : filterBuilder.Empty;

                var facetStage = new BsonDocument("$facet", new BsonDocument
                {
                    {
                        "summary", new BsonArray
                        {
                            new BsonDocument("$group", new BsonDocument
                            {
                                { "_id", BsonNull.Value },
                                { "totalTasks", new BsonDocument("$sum", 1) },
                                { "completedTasksCount", new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray
                                    {
                                        new BsonDocument("$in", new BsonArray { "$status", new BsonArray { (int)TaskStatus.Completed, 3, nameof(TaskStatus.Completed), "Completed", "completed", "3" } }), 1, 0
                                    }))
                                },
                                { "pendingTasksCount", new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray
                                    {
                                        new BsonDocument("$in", new BsonArray { "$status", new BsonArray { (int)TaskStatus.Pending, 1, 0, nameof(TaskStatus.Pending), "Pending", "pending", "1", "0" } }), 1, 0
                                    }))
                                },
                                { "inProgressTasksCount", new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray
                                    {
                                        new BsonDocument("$in", new BsonArray { "$status", new BsonArray { (int)TaskStatus.InProgress, 2, nameof(TaskStatus.InProgress), "InProgress", "inProgress", "in_progress", "In Progress", "2" } }), 1, 0
                                    }))
                                },
                                { "overdueTasksCount", new BsonDocument("$sum", new BsonDocument("$let", new BsonDocument
                                    {
                                        { "vars", new BsonDocument("remDate", new BsonDocument("$cond", new BsonArray
                                            {
                                                new BsonDocument("$eq", new BsonArray { new BsonDocument("$type", "$reminderDate"), "date" }),
                                                "$reminderDate",
                                                new BsonDocument("$cond", new BsonArray
                                                {
                                                    new BsonDocument("$eq", new BsonArray { new BsonDocument("$type", "$reminderDate"), "string" }),
                                                    new BsonDocument("$dateFromString", new BsonDocument { { "dateString", "$reminderDate" }, { "onError", BsonNull.Value } }),
                                                    BsonNull.Value
                                                })
                                            }))
                                        },
                                        { "in", new BsonDocument("$cond", new BsonArray
                                            {
                                                new BsonDocument("$and", new BsonArray
                                                {
                                                    new BsonDocument("$ne", new BsonArray { "$$remDate", BsonNull.Value }),
                                                    new BsonDocument("$lt", new BsonArray { "$$remDate", nowUtc }),
                                                    new BsonDocument("$not", new BsonArray
                                                    {
                                                        new BsonDocument("$in", new BsonArray { "$status", new BsonArray { (int)TaskStatus.Completed, 3, nameof(TaskStatus.Completed), "Completed", "completed", "3" } })
                                                    })
                                                }),
                                                1, 0
                                            })
                                        }
                                    }))
                                },
                                { "lowPriorityCount", new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray
                                    {
                                        new BsonDocument("$in", new BsonArray { "$priority", new BsonArray { (int)TaskPriority.Low, 1, 0, nameof(TaskPriority.Low), "Low", "low", "1", "0" } }), 1, 0
                                    }))
                                },
                                { "mediumPriorityCount", new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray
                                    {
                                        new BsonDocument("$in", new BsonArray { "$priority", new BsonArray { (int)TaskPriority.Medium, 2, nameof(TaskPriority.Medium), "Medium", "medium", "2" } }), 1, 0
                                    }))
                                },
                                { "highPriorityCount", new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray
                                    {
                                        new BsonDocument("$in", new BsonArray { "$priority", new BsonArray { (int)TaskPriority.High, 3, nameof(TaskPriority.High), "High", "high", "3" } }), 1, 0
                                    }))
                                },
                                { "urgentPriorityCount", new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray
                                    {
                                        new BsonDocument("$in", new BsonArray { "$priority", new BsonArray { (int)TaskPriority.Urgent, 4, nameof(TaskPriority.Urgent), "Urgent", "urgent", "4" } }), 1, 0
                                    }))
                                }
                            })
                        }
                    },
                    {
                        "labels", new BsonArray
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
                        }
                    },
                    {
                        "createdVelocity", new BsonArray
                        {
                            new BsonDocument("$project", new BsonDocument
                            {
                                { "effectiveCreatedOn", new BsonDocument("$cond", new BsonArray
                                    {
                                        new BsonDocument("$eq", new BsonArray { new BsonDocument("$type", "$createdOn"), "date" }),
                                        "$createdOn",
                                        new BsonDocument("$cond", new BsonArray
                                        {
                                            new BsonDocument("$eq", new BsonArray { new BsonDocument("$type", "$createdOn"), "string" }),
                                            new BsonDocument("$dateFromString", new BsonDocument
                                            {
                                                { "dateString", "$createdOn" },
                                                { "onError", BsonNull.Value }
                                            }),
                                            BsonNull.Value
                                        })
                                    })
                                }
                            }),
                            new BsonDocument("$match", new BsonDocument
                            {
                                { "effectiveCreatedOn", new BsonDocument
                                    {
                                        { "$ne", BsonNull.Value },
                                        { "$gte", startDateUtc },
                                        { "$lte", endDateUtc }
                                    }
                                }
                            }),
                            new BsonDocument("$group", new BsonDocument
                            {
                                { "_id", new BsonDocument("$dateToString", new BsonDocument
                                    {
                                        { "format", dateGroupingFormat },
                                        { "date", "$effectiveCreatedOn" }
                                    })
                                },
                                { "count", new BsonDocument("$sum", 1) }
                            })
                        }
                    },
                    {
                        "completedVelocity", new BsonArray
                        {
                            new BsonDocument("$project", new BsonDocument
                            {
                                { "rawCompletedDate", new BsonDocument("$cond", new BsonArray
                                    {
                                        new BsonDocument("$ne", new BsonArray { "$completedAt", BsonNull.Value }),
                                        "$completedAt",
                                        new BsonDocument("$cond", new BsonArray
                                        {
                                            new BsonDocument("$in", new BsonArray { "$status", new BsonArray { (int)TaskStatus.Completed, 3, nameof(TaskStatus.Completed), "Completed", "completed", "3" } }),
                                            new BsonDocument("$ifNull", new BsonArray { "$modifiedOn", "$createdOn" }),
                                            BsonNull.Value
                                        })
                                    })
                                }
                            }),
                            new BsonDocument("$project", new BsonDocument
                            {
                                { "effectiveCompletedAt", new BsonDocument("$cond", new BsonArray
                                    {
                                        new BsonDocument("$eq", new BsonArray { new BsonDocument("$type", "$rawCompletedDate"), "date" }),
                                        "$rawCompletedDate",
                                        new BsonDocument("$cond", new BsonArray
                                        {
                                            new BsonDocument("$eq", new BsonArray { new BsonDocument("$type", "$rawCompletedDate"), "string" }),
                                            new BsonDocument("$dateFromString", new BsonDocument
                                            {
                                                { "dateString", "$rawCompletedDate" },
                                                { "onError", BsonNull.Value }
                                            }),
                                            BsonNull.Value
                                        })
                                    })
                                }
                            }),
                            new BsonDocument("$match", new BsonDocument
                            {
                                { "effectiveCompletedAt", new BsonDocument
                                    {
                                        { "$ne", BsonNull.Value },
                                        { "$gte", startDateUtc },
                                        { "$lte", endDateUtc }
                                    }
                                }
                            }),
                            new BsonDocument("$group", new BsonDocument
                            {
                                { "_id", new BsonDocument("$dateToString", new BsonDocument
                                    {
                                        { "format", dateGroupingFormat },
                                        { "date", "$effectiveCompletedAt" }
                                    })
                                },
                                { "count", new BsonDocument("$sum", 1) }
                            })
                        }
                    }
                });

                var projectStage = new BsonDocument("$project", new BsonDocument
                {
                    { "_id", 0 },
                    { "totalTasks", new BsonDocument("$ifNull", new BsonArray { new BsonDocument("$arrayElemAt", new BsonArray { "$summary.totalTasks", 0 }), 0 }) },
                    { "completedTasksCount", new BsonDocument("$ifNull", new BsonArray { new BsonDocument("$arrayElemAt", new BsonArray { "$summary.completedTasksCount", 0 }), 0 }) },
                    { "pendingTasksCount", new BsonDocument("$ifNull", new BsonArray { new BsonDocument("$arrayElemAt", new BsonArray { "$summary.pendingTasksCount", 0 }), 0 }) },
                    { "inProgressTasksCount", new BsonDocument("$ifNull", new BsonArray { new BsonDocument("$arrayElemAt", new BsonArray { "$summary.inProgressTasksCount", 0 }), 0 }) },
                    { "overdueTasksCount", new BsonDocument("$ifNull", new BsonArray { new BsonDocument("$arrayElemAt", new BsonArray { "$summary.overdueTasksCount", 0 }), 0 }) },
                    { "completionRatePercentage", new BsonDocument("$cond", new BsonArray
                        {
                            new BsonDocument("$gt", new BsonArray { new BsonDocument("$ifNull", new BsonArray { new BsonDocument("$arrayElemAt", new BsonArray { "$summary.totalTasks", 0 }), 0 }), 0 }),
                            new BsonDocument("$round", new BsonArray
                            {
                                new BsonDocument("$multiply", new BsonArray
                                {
                                    new BsonDocument("$divide", new BsonArray
                                    {
                                        new BsonDocument("$ifNull", new BsonArray { new BsonDocument("$arrayElemAt", new BsonArray { "$summary.completedTasksCount", 0 }), 0 }),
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
                            { nameof(TaskPriority.Low), new BsonDocument("$ifNull", new BsonArray { new BsonDocument("$arrayElemAt", new BsonArray { "$summary.lowPriorityCount", 0 }), 0 }) },
                            { nameof(TaskPriority.Medium), new BsonDocument("$ifNull", new BsonArray { new BsonDocument("$arrayElemAt", new BsonArray { "$summary.mediumPriorityCount", 0 }), 0 }) },
                            { nameof(TaskPriority.High), new BsonDocument("$ifNull", new BsonArray { new BsonDocument("$arrayElemAt", new BsonArray { "$summary.highPriorityCount", 0 }), 0 }) },
                            { nameof(TaskPriority.Urgent), new BsonDocument("$ifNull", new BsonArray { new BsonDocument("$arrayElemAt", new BsonArray { "$summary.urgentPriorityCount", 0 }), 0 }) }
                        }
                    },
                    { "tasksByLabel", new BsonDocument("$arrayToObject", new BsonDocument("$ifNull", new BsonArray { "$labels", new BsonArray() })) },
                    { "dailyCompletionVelocity", new BsonDocument("$map", new BsonDocument
                        {
                            { "input", bucketList },
                            { "as", "day" },
                            { "in", new BsonDocument
                                {
                                    { "date", "$$day.displayDate" },
                                    { "createdCount", new BsonDocument("$let", new BsonDocument
                                        {
                                            { "vars", new BsonDocument("matched", new BsonDocument("$filter", new BsonDocument
                                                {
                                                    { "input", new BsonDocument("$ifNull", new BsonArray { "$createdVelocity", new BsonArray() }) },
                                                    { "as", "c" },
                                                    { "cond", new BsonDocument("$eq", new BsonArray { "$$c._id", "$$day.dateKey" }) }
                                                }))
                                            },
                                            { "in", new BsonDocument("$ifNull", new BsonArray { new BsonDocument("$arrayElemAt", new BsonArray { "$$matched.count", 0 }), 0 }) }
                                        })
                                    },
                                    { "completedCount", new BsonDocument("$let", new BsonDocument
                                        {
                                            { "vars", new BsonDocument("matched", new BsonDocument("$filter", new BsonDocument
                                                {
                                                    { "input", new BsonDocument("$ifNull", new BsonArray { "$completedVelocity", new BsonArray() }) },
                                                    { "as", "cmp" },
                                                    { "cond", new BsonDocument("$eq", new BsonArray { "$$cmp._id", "$$day.dateKey" }) }
                                                }))
                                            },
                                            { "in", new BsonDocument("$ifNull", new BsonArray { new BsonDocument("$arrayElemAt", new BsonArray { "$$matched.count", 0 }), 0 }) }
                                        })
                                    }
                                }
                            }
                        })
                    }
                });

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
    }
}

