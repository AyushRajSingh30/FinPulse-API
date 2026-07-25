using leadtracker.Api.Model.Enum;
using MongoDB.Bson.Serialization.Attributes;

namespace leadtracker.Api.Model.ResponseDto
{
    [BsonIgnoreExtraElements]
    public class CompanyListDto
    {
        public string Id { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public CompanyStatus Status { get; set; }
    }
}
