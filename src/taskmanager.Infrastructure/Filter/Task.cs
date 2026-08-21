using MongoDB.Bson;
using MongoDB.Driver;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Domain.Entities;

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
                else
                {
                    filters.Add(builder.Eq(t => t.IsArchived, false));
                }

                if (!string.IsNullOrWhiteSpace(filter.Label))
                {
                    filters.Add(builder.AnyEq(t => t.Labels, filter.Label));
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
