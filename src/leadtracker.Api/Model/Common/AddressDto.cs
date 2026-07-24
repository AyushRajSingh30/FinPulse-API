using leadtracker.Api.Model.Entity;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace leadtracker.Api.Model.Common
{
    public class AddressDto : AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? id { get; set; }

        public string? Street1 { get; set; }

        public string? Street2 { get; set; }

        public string? Landmark { get; set; }

        public string? City { get; set; }

        public string? State { get; set; }

        public string? PinCode { get; set; }

        public string? Country { get; set; }

        public bool IsPrimary { get; set; }
    }
}
