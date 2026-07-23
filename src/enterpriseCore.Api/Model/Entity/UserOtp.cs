using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace enterpriseCore.Api.Model.Entity
{
    public class UserOtp : AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; }

        public string Email { get; set; }

        public string OtpCode { get; set; }

        public DateTime OtpExpiry { get; set; }

        public string IpAddress { get; set; }

        public int Attempts { get; set; } = 0;

        public bool IsUsed { get; set; } = false;
    }
}
