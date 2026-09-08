using MongoDB.Bson;
using MongoDB.Driver;
using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Domain.Entities;

namespace taskmanager.Infrastructure.Filter
{
    public static class Label
    {
        public static FilterDefinition<LabelItem> BuildFilter(string userId, string? companyId, LabelFilterDto? filter = null)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<LabelItem>.Filter;
            var filters = new List<FilterDefinition<LabelItem>>
            {
                builder.Eq(l => l.CreatedBy, userId)
            };

            if (!string.IsNullOrWhiteSpace(companyId))
            {
                filters.Add(builder.Eq(l => l.CompanyId, companyId));
            }

            if (!string.IsNullOrWhiteSpace(filter?.SearchQuery))
            {
                filters.Add(builder.Regex(l => l.Name, new BsonRegularExpression(filter.SearchQuery, "i")));
            }

            if (filter?.IsArchived.HasValue == true)
            {
                filters.Add(builder.Eq(l => l.IsArchived, filter.IsArchived.Value));
            }
            else
            {
                filters.Add(builder.Ne(l => l.IsArchived, true));
            }

            return builder.And(filters);
        }

        public static FilterDefinition<LabelItem> BuildFilter(LoggingProperties loggingProperties, LabelFilterDto? filter = null)
        {
            return BuildFilter(loggingProperties?.UserID!, loggingProperties?.CompanyId, filter);
        }
    }
}
