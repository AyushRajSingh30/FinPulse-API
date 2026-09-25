using taskmanager.Domain.Enums;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace taskmanager.Domain.Entities
{
    [BsonIgnoreExtraElements]
    public class Users : AuditableEntity
    {
        [BsonRepresentation(BsonType.ObjectId)]
        [BsonElement("_id")]
        public string Id { get; set; }
        public string FName { get; set; }
        public string LName { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public UserRole Role { get; set; }
        public UserStatus Status { get; set; }
        public bool IsLocked { get; set; } = false;
        public int? NumberOfAttempts { get; set; } = 0;
        public DateTime PasswordUpdateOn { get; set; }
        public DateTime LastLogin { get; set; }

        // Two Factor Authentication support
        public bool TwoFactorEnabled { get; set; } = false;

        public AuthProvider AuthProvider { get; set; }    // Local, Google, Microsoft
        public string? ProviderUserId { get; set; }       // Google sub or Microsoft oid
        public string? ProfilePicture { get; set; }
        public string? PhoneCode { get; set; }
        public string? PhoneNumber { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string CompanyId { get; set; } = string.Empty;
        public string? Designation { get; set; }

        [BsonElement("isPrimary")]
        public bool IsPrimary { get; set; } = false;
    }
}
