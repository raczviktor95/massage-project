using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MassageProject.Api.Data;

public abstract class MongoDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
