using taskmanager.Domain.Enums;
using MongoDB.Bson.Serialization.Attributes;

namespace taskmanager.Application.DTOs.ResponseDto
{
    [BsonIgnoreExtraElements]
    public class UserDetailDto
    {
        [BsonId]
        [BsonElement("_id")]
        public string Id { get; set; } = string.Empty;

        [BsonElement("fName")]
        public string? FName { get; set; }

        [BsonElement("lName")]
        public string? LName { get; set; }

        [BsonIgnore]
        [System.Text.Json.Serialization.JsonIgnore]
        public string? Name { get; set; }

        [BsonElement("email")]
        public string Email { get; set; } = string.Empty;

        [BsonElement("role")]
        public UserRole Role { get; set; }

        [BsonElement("status")]
        public UserStatus Status { get; set; }

        [BsonElement("phoneCode")]
        public string? PhoneCode { get; set; }

        [BsonElement("phoneNumber")]
        public string? PhoneNumber { get; set; }

        [BsonElement("designation")]
        public string? Designation { get; set; }

        [BsonElement("profilePicture")]
        public string? ProfilePicture { get; set; }

        [BsonElement("authProvider")]
        public AuthProvider AuthProvider { get; set; }

        [BsonElement("companyName")]
        public string? CompanyName { get; set; }

        [BsonElement("twoFactorEnabled")]
        public bool TwoFactorEnabled { get; set; } = false;

        [BsonElement("isPrimary")]
        public bool IsPrimary { get; set; } = false;
    }
}
