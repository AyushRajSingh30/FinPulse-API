using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace enterpriseCore.Api.Model.Entity
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class AuditableEntity
    {
        public DateTime CreatedOn { get; set; }
        public DateTime ModifiedOn { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string? CreatedBy { get; set; }
        [BsonRepresentation(BsonType.ObjectId)]
        public string? ModifiedBy { get; set; }
    }
}
