using leadtracker.Api.Model.Common;
using leadtracker.Api.Model.Enum;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
namespace leadtracker.Api.Model.Entity
{
    public class Company: AuditableEntity
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        [BsonElement("companyName")]
        public string CompanyName { get; set; }

        [BsonElement("companyEmail")]
        public string CompanyEmail { get; set; }

        [BsonElement("phoneNumber")]
        public string PhoneNumber { get; set; }

        [BsonElement("address")]
        public List<AddressDto> Address { get; set; }

        [BsonElement("gstNumber")]
        public string GstNumber { get; set; }

        [BsonElement("status")]
        public CompanyStatus Status { get; set; }

        [BsonElement("statusComment")]
        public string StatusComment { get; set; }

        [BsonElement("logoUrl")]
        public string LogoUrl { get; set; }

        [BsonElement("phoneCode")]
        public string? PhoneCode { get; set; }

        [BsonElement("currency")]
        public string? Currency { get; set; }
    }
}
