using leadtracker.Api.Model.Enum;
using MongoDB.Bson.Serialization.Attributes;

namespace leadtracker.Api.Model.ResponseDto
{
    [BsonIgnoreExtraElements]
    public class UserListDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public UserRole Role { get; set; }
        public UserStatus Status { get; set; }
    }
}
