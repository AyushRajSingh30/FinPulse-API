using MongoDB.Bson;
using MongoDB.Driver;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Domain.Entities;
using taskmanager.Domain.Enums;
using TaskStatus = taskmanager.Domain.Enums.TaskStatus;

namespace taskmanager.Infrastructure.Filter
{
    public static class Task
    {
        public static FilterDefinition<TaskItem> BuildFilter(string userId, string companyId, TaskFilterDto? filter = null)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            if (string.IsNullOrWhiteSpace(companyId))
            {
                throw new ArgumentException("CompanyId is mandatory and cannot be null or empty.", nameof(companyId));
            }

            var builder = Builders<TaskItem>.Filter;
            var filters = new List<FilterDefinition<TaskItem>>
            {
                builder.Eq(t => t.CreatedBy, userId),
                builder.Eq(t => t.CompanyId, companyId)
            };

            if (filter != null)
            {
                // Statuses filter
                if (filter.Statuses != null && filter.Statuses.Count > 0)
                {
                    filters.Add(builder.In(t => t.Status, filter.Statuses));
                }

                // Priorities filter
                if (filter.Priorities != null && filter.Priorities.Count > 0)
                {
                    filters.Add(builder.In(t => t.Priority, filter.Priorities));
                }

                if (filter.IsPinned.HasValue)
                {
                    filters.Add(builder.Eq(t => t.IsPinned, filter.IsPinned.Value));
                }

                if (filter.IsArchived.HasValue)
                {
                    filters.Add(builder.Eq(t => t.IsArchived, filter.IsArchived.Value));
                }
                else
                {
                    filters.Add(builder.Eq(t => t.IsArchived, false));
                }

                // Labels filter
                if (filter.Labels != null && filter.Labels.Count > 0)
                {
                    var cleanLabels = filter.Labels.Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
                    if (cleanLabels.Count > 0)
                    {
                        filters.Add(builder.AnyIn(t => t.Labels, cleanLabels));
                    }
                }

                // Due Date Range (filtering by ReminderDate)
                if (filter.DueDateFrom.HasValue)
                {
                    filters.Add(builder.Gte(t => t.ReminderDate, filter.DueDateFrom.Value));
                }

                if (filter.DueDateTo.HasValue)
                {
                    filters.Add(builder.Lte(t => t.ReminderDate, filter.DueDateTo.Value));
                }

                if (!string.IsNullOrWhiteSpace(filter.SearchQuery))
                {
                    filters.Add(builder.Text(filter.SearchQuery));
                }
            }

            return builder.And(filters);
        }

        public static FilterDefinition<TaskItem> BuildFilter(LoggingProperties loggingProperties, TaskFilterDto? filter = null)
        {
            return BuildFilter(loggingProperties?.UserID!, loggingProperties?.CompanyId!, filter);
        }
    }
}
