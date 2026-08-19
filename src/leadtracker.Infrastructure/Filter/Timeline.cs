using leadtracker.Application.DTOs.RequestDto;
using leadtracker.Domain.Entities;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Text.RegularExpressions;

namespace leadtracker.Infrastructure.Filter
{
    public static class Timeline
    {
        public static FilterDefinition<TimelineEvent> BuildFilter(TimelineFilterDto filter, string? currentUserId = null, string? currentCompanyId = null)
        {
            var builder = Builders<TimelineEvent>.Filter;
            var filters = new List<FilterDefinition<TimelineEvent>>();

            if (!string.IsNullOrWhiteSpace(currentCompanyId))
            {
                filters.Add(builder.Eq(t => t.CompanyId, currentCompanyId));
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

            if (!string.IsNullOrWhiteSpace(filter.PerformedByUserId))
            {
                filters.Add(builder.Eq(t => t.CreatedBy, filter.PerformedByUserId));
            }

            if (!string.IsNullOrWhiteSpace(filter.CompanyId))
            {
                filters.Add(builder.Eq(t => t.CompanyId, filter.CompanyId));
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
                var regex = new BsonRegularExpression(Regex.Escape(filter.SearchQuery), "i");
                var titleFilter = builder.Regex(t => t.Title, regex);
                var descFilter = builder.Regex(t => t.Description, regex);
                var entityNameFilter = builder.Regex(t => t.EntityName, regex);
                var performedByNameFilter = builder.Regex(t => t.PerformedByName, regex);

                filters.Add(builder.Or(titleFilter, descFilter, entityNameFilter, performedByNameFilter));
            }

            return filters.Any() ? builder.And(filters) : builder.Empty;
        }
    }
}
