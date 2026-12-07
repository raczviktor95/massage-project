using MassageProject.Api.Data;
using MassageProject.Api.Models;
using MassageProject.Api.Services;
using MongoDB.Driver;
using Moq;
using Xunit;

namespace MassageProject.UnitTests;

public class AppointmentAccessTests
{
    private const string Id = "665000000000000000000123";
    private readonly Appointment booking = new() { Id = Id, CustomerId = "customer-a", MasseurId = "masseur-a" };
    private readonly Mock<IMongoRepository<Appointment>> repository = new(MockBehavior.Strict);
    private readonly Mock<IMongoCollection<Appointment>> appointments = new(MockBehavior.Strict);
    private readonly AppointmentService service;

    public AppointmentAccessTests()
    {
        var database = new Mock<IMongoDatabase>();
        database.Setup(db => db.GetCollection<Appointment>("appointment", null)).Returns(appointments.Object);
        service = new AppointmentService(repository.Object, database.Object);
    }

    [Theory]
    [InlineData("customer-a", "customer", true)]
    [InlineData("customer-b", "customer", false)]
    [InlineData("masseur-a", "masseur", true)]
    [InlineData("masseur-b", "masseur", false)]
    [InlineData("admin-a", "admin", true)]
    public async Task Read_checks_access_to_the_requested_booking(string user, string role, bool allowed)
    {
        repository.Setup(db => db.GetByIdAsync(Id, CancellationToken.None)).ReturnsAsync(booking);

        var result = await service.GetByIdAsync(Id, user, role, CancellationToken.None);

        Assert.Equal(allowed ? ServiceResultStatus.Success : ServiceResultStatus.Forbid, result.Status);
        Assert.Same(allowed ? booking : null, result.Value);
    }

    [Theory]
    [InlineData(true, ServiceResultStatus.Forbid)]
    [InlineData(false, ServiceResultStatus.NotFound)]
    public async Task Rejected_delete_performs_only_a_lookup(bool exists, ServiceResultStatus expected)
    {
        repository.Setup(db => db.GetByIdAsync(Id, CancellationToken.None)).ReturnsAsync(exists ? booking : null);

        var result = await service.DeleteAsync(Id, "customer-b", "customer", CancellationToken.None);

        Assert.Equal(expected, result.Status);
        repository.Verify(db => db.GetByIdAsync(Id, CancellationToken.None), Times.Once);
        repository.VerifyNoOtherCalls();
        appointments.VerifyNoOtherCalls();
    }
}
