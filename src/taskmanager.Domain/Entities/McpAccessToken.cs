using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace taskmanager.Domain.Entities
{
    public class McpAccessToken : AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// SHA-256 hash of the secret token. The raw token is NEVER stored in the database.
        /// </summary>
        public string TokenHash { get; set; } = string.Empty;

        /// <summary>
        /// Masked preview or prefix of the token (e.g., "mcp_live_••••••3a4f") for identification in UI.
        /// </summary>
        public string TokenPrefix { get; set; } = string.Empty;

        /// <summary>
        /// Scopes granted to this token (e.g. "full", "finance:read", "finance:write").
        /// </summary>
        public List<string> Scopes { get; set; } = new List<string>();

        /// <summary>
        /// Expiration timestamp in UTC.
        /// </summary>
        public DateTime ExpiresAt { get; set; }

        /// <summary>
        /// Timestamp of last successful API authentication.
        /// </summary>
        public DateTime? LastUsedAt { get; set; }

        /// <summary>
        /// Flag indicating whether the token has been manually revoked.
        /// </summary>
        public bool IsRevoked { get; set; } = false;

        public bool IsExpired => DateTime.UtcNow >= ExpiresAt;

        public bool IsActive => !IsRevoked && !IsExpired;
    }
}
