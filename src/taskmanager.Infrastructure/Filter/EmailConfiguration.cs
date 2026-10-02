using MongoDB.Driver;
using taskmanager.Domain.Entities;

namespace taskmanager.Infrastructure.Filter
{
    public static class EmailConfiguration
    {
        public static FilterDefinition<Domain.Entities.EmailConfiguration> BuildCompanyFilter(string companyId)
        {
            if (string.IsNullOrWhiteSpace(companyId))
            {
                throw new ArgumentException("CompanyId is mandatory and cannot be null or empty.", nameof(companyId));
            }

            var builder = Builders<Domain.Entities.EmailConfiguration>.Filter;
            return builder.Eq(e => e.CompanyId, companyId);
        }

        public static FilterDefinition<Domain.Entities.EmailConfiguration> BuildGlobalOrSuperAdminFilter(string externalCompanyId, string externalUser)
        {
            var builder = Builders<Domain.Entities.EmailConfiguration>.Filter;
            return builder.And(
                builder.Eq(e => e.CompanyId, externalCompanyId),
                builder.Eq(e => e.CreatedBy, externalUser)
            );
        }

        public static FilterDefinition<Domain.Entities.EmailConfiguration> BuildIdFilter(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Id is mandatory and cannot be null or empty.", nameof(id));
            }

            var builder = Builders<Domain.Entities.EmailConfiguration>.Filter;
            return builder.Eq(e => e.Id, id);
        }
    }
}
