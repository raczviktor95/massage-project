namespace MassageProject.Api.Data;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class BsonCollectionAttribute : Attribute
{
    public BsonCollectionAttribute(string name) => Name = name;

    public string Name { get; }
}
