using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using taskmanager.Domain.Entities;
using taskmanager.Domain.Enums;

namespace taskmanager.Application.DTOs.ResponseDto
{
    [BsonIgnoreExtraElements]
    public class UserCompanyDetailsDto
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("company")]
        public Company? Company { get; set; }

        [BsonElement("primaryContact")]
        public PrimaryContactDto? PrimaryContact { get; set; }

        /// <summary>
        /// Mapped primary user detail for backward compatibility with frontend consumers.
        /// </summary>
        //public UserDetailDto? PrimaryUser => PrimaryContact != null ? new UserDetailDto
        //{
        //    Id = Id ?? string.Empty,
        //    FName = PrimaryContact.FName ?? string.Empty,
        //    LName = PrimaryContact.LName ?? string.Empty,
        //    Email = PrimaryContact.Email ?? string.Empty,
        //    PhoneCode = PrimaryContact.PhoneCode,
        //    PhoneNumber = PrimaryContact.PhoneNumber,
        //    Designation = PrimaryContact.Designation,
        //    Role = PrimaryContact.Role,
        //    CompanyName = Company?.CompanyName ?? string.Empty,
        //    IsPrimary = PrimaryContact.IsPrimary
        //} : null;
    }

    [BsonIgnoreExtraElements]
    public class PrimaryContactDto
    {
        [BsonElement("fName")]
        public string? FName { get; set; }

        [BsonElement("lName")]
        public string? LName { get; set; }

        [BsonElement("email")]
        public string? Email { get; set; }

        [BsonElement("phoneCode")]
        public string? PhoneCode { get; set; }

        [BsonElement("phoneNumber")]
        public string? PhoneNumber { get; set; }

        [BsonElement("designation")]
        public string? Designation { get; set; }

        //[BsonElement("userRole")]
        //public string? UserRole { get; set; }

        //[BsonElement("role")]
        //public UserRole Role { get; set; }

        //[BsonElement("isPrimary")]
        //public bool IsPrimary { get; set; }
    }
}
