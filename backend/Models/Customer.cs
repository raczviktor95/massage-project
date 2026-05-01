using System.ComponentModel.DataAnnotations;
using MassageProject.Api.Data;
using MongoDB.Bson.Serialization.Attributes;

namespace MassageProject.Api.Models;

[BsonCollection("customers")]
public sealed class Customer : MongoDocument
{
    public string? UserId { get; set; }

    [Required]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Phone { get; set; } = string.Empty;

    public string? Notes { get; set; }
}
