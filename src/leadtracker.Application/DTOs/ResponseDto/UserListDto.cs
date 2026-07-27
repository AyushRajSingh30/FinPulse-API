using leadtracker.Domain.Enums;
using MongoDB.Bson.Serialization.Attributes;

namespace leadtracker.Application.DTOs.ResponseDto
{
    [BsonIgnoreExtraElements]
    public class UserListDto
    {
        [BsonId]
        [BsonElement("_id")]
        public string Id { get; set; } = string.Empty;

        [BsonElement("name")]
        public string Name { get; set; } = string.Empty;

        [BsonElement("email")]
        public string Email { get; set; } = string.Empty;

        [BsonElement("phoneNumber")]
        public string PhoneNumber { get; set; } = string.Empty;

        [BsonElement("role")]
        public UserRole Role { get; set; }

        [BsonElement("status")]
        public UserStatus Status { get; set; }
    }
}
