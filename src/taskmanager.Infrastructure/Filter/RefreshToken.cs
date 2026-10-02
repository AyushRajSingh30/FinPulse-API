using MongoDB.Driver;
using taskmanager.Domain.Entities;

namespace taskmanager.Infrastructure.Filter
{
    public static class RefreshToken
    {
        public static FilterDefinition<Domain.Entities.RefreshToken> BuildTokenFilter(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new ArgumentException("Token is mandatory and cannot be null or empty.", nameof(token));
            }

            var builder = Builders<Domain.Entities.RefreshToken>.Filter;
            return builder.Eq(x => x.Token, token);
        }
    }
}
