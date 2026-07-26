using leadtracker.Api.Model.Enum;
using MongoDB.Bson.Serialization.Attributes;

namespace leadtracker.Api.Model.ResponseDto
{
    [BsonIgnoreExtraElements]
    public class CompanyListDto
    {
        [BsonId]
        [BsonElement("_id")]
        public string Id { get; set; } = string.Empty;

        [BsonElement("companyName")]
        public string CompanyName { get; set; } = string.Empty;

        [BsonElement("email")]
        public string Email { get; set; } = string.Empty;

        [BsonElement("phoneNumber")]
        public string PhoneNumber { get; set; } = string.Empty;

        [BsonElement("country")]
        public string Country { get; set; } = string.Empty;

        [BsonElement("status")]
        public CompanyStatus Status { get; set; }
    }
}
