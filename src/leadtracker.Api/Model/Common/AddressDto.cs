using leadtracker.Api.Model.Entity;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace leadtracker.Api.Model.Common
{
    public class AddressDto : AuditableEntity
    {
        private string? _id = ObjectId.GenerateNewId().ToString();

        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? id
        {
            get => string.IsNullOrWhiteSpace(_id) || !ObjectId.TryParse(_id, out _)
                ? (_id = ObjectId.GenerateNewId().ToString())
                : _id;
            set => _id = string.IsNullOrWhiteSpace(value) || !ObjectId.TryParse(value, out _)
                ? ObjectId.GenerateNewId().ToString()
                : value;
        }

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
