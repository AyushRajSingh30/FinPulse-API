using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Domain.Entities;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace taskmanager.Infrastructure.Filter
{
    public static class Task
    {
        public static FilterDefinition<TaskItem> BuildFilter(TaskFilterDto filter, string? userId = null, string? companyId = null)
        {
            var builder = Builders<TaskItem>.Filter;
            var filters = new List<FilterDefinition<TaskItem>>();

            if (!string.IsNullOrWhiteSpace(userId))
            {
                filters.Add(builder.Eq(t => t.UserId, userId));
            }

            if (!string.IsNullOrWhiteSpace(companyId))
            {
                filters.Add(builder.Eq(t => t.CompanyId, companyId));
            }

            if (filter == null)
            {
                return filters.Any() ? builder.And(filters) : builder.Empty;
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

            return filters.Any() ? builder.And(filters) : builder.Empty;
        }
    }
}
