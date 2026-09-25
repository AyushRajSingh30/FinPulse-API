using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace taskmanager.Domain.Entities
{
    public class EmailConfiguration : AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        [BsonElement("companyId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? CompanyId { get; set; }

        [BsonElement("deliveryMethod")]
        public string DeliveryMethod { get; set; } = "Smtp"; // "Default" or "Smtp"

        [BsonElement("provider")]
        public string Provider { get; set; } = "Gmail";

        [BsonElement("host")]
        public string Host { get; set; } = string.Empty;

        [BsonElement("port")]
        public int Port { get; set; } = 587;

        [BsonElement("enableSsl")]
        public bool EnableSsl { get; set; } = true;

        [BsonElement("username")]
        public string Username { get; set; } = string.Empty;

        [BsonElement("password")]
        public string Password { get; set; } = string.Empty;

        [BsonElement("fromEmail")]
        public string FromEmail { get; set; } = string.Empty;

        [BsonElement("fromName")]
        public string? FromName { get; set; }

        [BsonElement("isEnabled")]
        public bool IsEnabled { get; set; } = true;

        [BsonElement("isVerified")]
        public bool IsVerified { get; set; } = false;

        [BsonElement("lastTestedAt")]
        public DateTime? LastTestedAt { get; set; }

        [BsonElement("lastTestError")]
        public string? LastTestError { get; set; }
    }
}
