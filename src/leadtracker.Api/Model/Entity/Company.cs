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

        [BsonElement("phoneCode")]
        public string PhoneCode { get; set; } = string.Empty;

        [BsonElement("phoneNumber")]
        public string PhoneNumber { get; set; } = string.Empty;

        [BsonElement("address")]
        public AddressDto Address { get; set; } = null!;

        [BsonElement("status")]
        public CompanyStatus Status { get; set; }

        [BsonElement("statusComment")]
        public string? StatusComment { get; set; }

        [BsonElement("logoUrl")]
        public string LogoUrl { get; set; } = string.Empty;

    }
}
