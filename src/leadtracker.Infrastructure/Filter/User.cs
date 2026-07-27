using leadtracker.Application.DTOs.RequestDto;
using leadtracker.Domain.Entities;
using leadtracker.Domain.Enums;
using MongoDB.Driver;
using System.Text.RegularExpressions;

namespace leadtracker.Infrastructure.Filter
{
    public static class User
    {
        public static FilterDefinition<Users> BuildFilter(UserFilterDto filter)
        {
            var builder = Builders<Users>.Filter;
            var mongoFilter = builder.Empty;

            if (filter == null)
            {
                return mongoFilter;
            }

            if (!string.IsNullOrEmpty(filter.SearchQuery))
            {
                var searchRegex = new MongoDB.Bson.BsonRegularExpression($"^{Regex.Escape(filter.SearchQuery)}", "i");
                var searchFilter = builder.Or(
                    builder.Regex(u => u.FName, searchRegex),
                    builder.Regex(u => u.LName, searchRegex),
                    builder.Regex(u => u.Email, searchRegex)
                );
                mongoFilter = builder.And(mongoFilter, searchFilter);
            }

            if (filter.Role.HasValue)
            {
                mongoFilter = builder.And(mongoFilter, builder.Eq(u => u.Role, filter.Role.Value));
            }

            if (filter.Status.HasValue)
            {
                mongoFilter = builder.And(mongoFilter, builder.Eq(u => u.Status, filter.Status.Value));
            }

            if (!string.IsNullOrEmpty(filter.CompanyId))
            {
                mongoFilter = builder.And(mongoFilter, builder.Eq(u => u.CompanyId, filter.CompanyId));
            }

            return mongoFilter;
        }
    }
}
