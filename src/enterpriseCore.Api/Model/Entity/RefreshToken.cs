using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace enterpriseCore.Api.Model.Entity
{
    public class RefreshToken : AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; }

        public string Token { get; set; }

        public string IpAddress { get; set; }

        public DateTime Expires { get; set; }

        public bool IsExpired => DateTime.UtcNow >= Expires;
    }
}
