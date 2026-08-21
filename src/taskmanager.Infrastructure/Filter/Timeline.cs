using MongoDB.Driver;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Domain.Entities;

namespace taskmanager.Infrastructure.Filter
{
    public static class Timeline
    {
        public static FilterDefinition<TimelineEvent> BuildFilter(TimelineFilterDto? filter, LoggingProperties loggingProperties)
        {
            var builder = Builders<TimelineEvent>.Filter;
            var filters = new List<FilterDefinition<TimelineEvent>>();

            if (!string.IsNullOrWhiteSpace(loggingProperties?.CompanyId))
            {
                filters.Add(builder.Eq(t => t.CompanyId, loggingProperties.CompanyId));
            }

            if (!string.IsNullOrWhiteSpace(loggingProperties?.UserID))
            {
                filters.Add(builder.Eq(t => t.CreatedBy, loggingProperties.UserID));
            }

            if (filter == null)
            {
                return filters.Any() ? builder.And(filters) : builder.Empty;
            }

            if (filter.EntityType.HasValue)
            {
                filters.Add(builder.Eq(t => t.EntityType, filter.EntityType.Value));
            }

            if (!string.IsNullOrWhiteSpace(filter.EntityId))
            {
                filters.Add(builder.Eq(t => t.EntityId, filter.EntityId));
            }

            if (!string.IsNullOrWhiteSpace(filter.DocumentId))
            {
                filters.Add(builder.Eq(t => t.DocumentId, filter.DocumentId));
            }

            if (filter.Action.HasValue)
            {
                filters.Add(builder.Eq(t => t.Action, filter.Action.Value));
            }

            if (filter.StartDate.HasValue)
            {
                filters.Add(builder.Gte(t => t.CreatedOn, filter.StartDate.Value));
            }

            if (filter.EndDate.HasValue)
            {
                filters.Add(builder.Lte(t => t.CreatedOn, filter.EndDate.Value));
            }

            if (!string.IsNullOrWhiteSpace(filter.SearchQuery))
            {
                filters.Add(builder.Text(filter.SearchQuery));
            }

            return filters.Any() ? builder.And(filters) : builder.Empty;
        }
    }
}
