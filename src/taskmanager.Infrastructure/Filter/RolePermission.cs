using MongoDB.Driver;
using taskmanager.Domain.Entities;

namespace taskmanager.Infrastructure.Filter
{
    public static class RolePermission
    {
        public static FilterDefinition<Domain.Entities.RolePermission> BuildUserFilter(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("UserId is mandatory and cannot be null or empty.", nameof(userId));
            }

            var builder = Builders<Domain.Entities.RolePermission>.Filter;
            return builder.Eq(rp => rp.UserId, userId);
        }

        public static FilterDefinition<Domain.Entities.RolePermission> BuildIdFilter(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Id is mandatory and cannot be null or empty.", nameof(id));
            }

            var builder = Builders<Domain.Entities.RolePermission>.Filter;
            return builder.Eq(rp => rp.Id, id);
        }
    }
}
