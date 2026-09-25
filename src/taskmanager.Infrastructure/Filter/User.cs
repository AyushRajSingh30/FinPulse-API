using MongoDB.Bson;
using MongoDB.Driver;
using System.Text.RegularExpressions;
using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Domain.Entities;
using taskmanager.Domain.Enums;

namespace taskmanager.Infrastructure.Filter
{
    public static class User
    {
        public static FilterDefinition<Users> BuildFilter(UserFilterDto? filter)
        {
            var builder = Builders<Users>.Filter;

            if (filter == null)
            {
                return builder.Empty;
            }

            var filters = new List<FilterDefinition<Users>>();

            if (!string.IsNullOrWhiteSpace(filter.SearchQuery))
            {
                var searchRegex = new BsonRegularExpression($"^{Regex.Escape(filter.SearchQuery)}", "i");
                filters.Add(builder.Or(
                    builder.Regex(u => u.FName, searchRegex),
                    builder.Regex(u => u.LName, searchRegex),
                    builder.Regex(u => u.Email, searchRegex)
                ));
            }

            if (filter.Role.HasValue)
            {
                filters.Add(builder.Eq(u => u.Role, filter.Role.Value));
            }

            if (filter.Status.HasValue)
            {
                filters.Add(builder.Eq(u => u.Status, filter.Status.Value));
            }

            if (!string.IsNullOrWhiteSpace(filter.CompanyId))
            {
                filters.Add(builder.Eq(u => u.CompanyId, filter.CompanyId));
            }

            return filters.Count > 0 ? builder.And(filters) : builder.Empty;
        }

        public static FilterDefinition<Users> BuildUserCompanyFilter(string companyId ,UserCompanyFilterDto filter)
        {
            var builder = Builders<Users>.Filter;
            var filters = new List<FilterDefinition<Users>>();

            // Mandatory
            filters.Add(builder.Eq(u => u.CompanyId, filter.CompanyId ?? companyId));

            if (!string.IsNullOrWhiteSpace(filter.UserId))
            {
                filters.Add(builder.Eq(u => u.Id, filter.UserId));
            }

            if (!string.IsNullOrWhiteSpace(filter.CompanyId))
            {
                filters.Add(builder.Eq(u => u.CompanyId, filter.CompanyId));
            }

            if (filter.IsPrimary.HasValue)
            {
                filters.Add(builder.Eq(u => u.IsPrimary, filter.IsPrimary.Value));
            }

            return filters.Count > 0 ? builder.And(filters) : builder.Empty;
        }

        //public static FilterDefinition<Users> BuildFilter(UserCompanyFilterDto? filter) => BuildUserCompanyFilter(filter);
    }
}
