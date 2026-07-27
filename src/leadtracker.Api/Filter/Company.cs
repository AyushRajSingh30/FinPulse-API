using LeadTracker.Model.RequestDto;
using MongoDB.Driver;
using System.Text.RegularExpressions;

namespace leadtracker.Api.Filter
{
    public static class Company
    {
        public static FilterDefinition<Model.Entity.Company> BuildFilter(CompanyFilterDto filter)
        {
            var builder = Builders<Model.Entity.Company>.Filter;
            var mongoFilter = builder.Empty;

            if (filter == null)
            {
                return mongoFilter;
            }

            if (!string.IsNullOrEmpty(filter.SearchQuery))
            {
                var searchRegex = new MongoDB.Bson.BsonRegularExpression($"^{Regex.Escape(filter.SearchQuery)}", "i");
                var searchFilter = builder.Or(
                    builder.Regex(c => c.CompanyName, searchRegex),
                    builder.Regex(c => c.CompanyEmail, searchRegex)
                );
                mongoFilter = builder.And(mongoFilter, searchFilter);
            }

            if (filter.Status.HasValue)
            {
                mongoFilter = builder.And(mongoFilter, builder.Eq(c => c.Status, filter.Status.Value));
            }

            return mongoFilter;
        }
    }
}
