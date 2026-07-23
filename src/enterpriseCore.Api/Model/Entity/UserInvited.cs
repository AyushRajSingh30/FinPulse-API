using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace enterpriseCore.Api.Model.Entity
{
    public class UserInvited : AuditableEntity
    {
        [BsonRepresentation(BsonType.ObjectId)]
        [BsonElement("_id")]
        public string Id { get; set; }
        public string UserId { get; set; }
        public string Email { get; set; }
        public string Token { get; set; }
        public DateTime ExpiresAt { get; set; }
    }
}
