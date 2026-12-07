using MassageProject.Api.Models;
using MassageProject.Api.Contracts.Appointments;
using MassageProject.Api.Data;
using MassageProject.Api.Services;
using MassageProject.Api.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Driver;

ConventionRegistry.Register("ExpiryTests", new ConventionPack
{
    new CamelCaseElementNameConvention(), new IgnoreIfNullConvention(true)
}, _ => true);

// Dedicated test database only. Never accept a production database name.
var connection = Environment.GetEnvironmentVariable("EXPIRY_TEST_MONGO")
    ?? throw new InvalidOperationException("Set EXPIRY_TEST_MONGO to the disposable test MongoDB.");
var client = new MongoClient(connection);
var databaseName = "massage_expiry_test_" + Guid.NewGuid().ToString("N");
var database = client.GetDatabase(databaseName);
var appointments = database.GetCollection<Appointment>("appointment");
var availabilities = database.GetCollection<Availability>("availability");
var options = Options.Create(new AppointmentExpirySettings { IntervalSeconds = 1, BatchSize = 100 });
var processor = new AppointmentExpiryProcessor(database, TimeProvider.System, options);
var now = DateTimeOffset.FromUnixTimeMilliseconds(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()).UtcDateTime;
var passed = 0;
var fixtureNumber = 0;

Appointment NewAppointment(string status = "pending", DateTime? expires = null)
{
    var start = now.AddDays(2).AddHours(fixtureNumber++ * 2);
    return new Appointment
    {
    Id = ObjectId.GenerateNewId().ToString(), CustomerId = "test-customer", MasseurId = "test-masseur",
    MassageTypeId = "665000000000000000000123", Status = status, ExpiresAtUtc = expires,
    StartTime = start, EndTime = start.AddHours(1), CreatedAt = now
    };
}
void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}
void Pass(string message) { passed++; Console.WriteLine("PASS " + message); }
async Task<Appointment> Reload(Appointment appointment) =>
    await appointments.Find(x => x.Id == appointment.Id).SingleAsync();

try
{
    await database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1));
    var expired = NewAppointment(expires: now.AddMinutes(-1));
    var future = NewAppointment(expires: now.AddHours(1));
    var confirmed = NewAppointment("confirmed", now.AddMinutes(-1));
    var withoutDeadline = NewAppointment();
    await appointments.InsertManyAsync([expired, future, confirmed, withoutDeadline]);
    Check(await processor.ProcessAsync(CancellationToken.None) == 1, "Exactly one appointment must expire.");
    var cancelled = await Reload(expired);
    Check(cancelled.Status == "cancelled" && !cancelled.ExpiryReleasePending && cancelled.ExpiresAtUtc == null,
        "Expired appointment must be cancelled and fully released.");
    var slot = await availabilities.Find(x => x.Id == expired.Id).SingleAsync();
    Check(slot.MasseurId == expired.MasseurId && slot.StartTime == expired.StartTime && slot.EndTime == expired.EndTime,
        "Released interval differs from the original booking.");
    Pass("expired booking cancelled and its exact interval released");

    Check((await Reload(future)).Status == "pending" && (await Reload(confirmed)).Status == "confirmed"
        && (await Reload(withoutDeadline)).Status == "pending", "Unexpired/confirmed/undated bookings changed.");
    Pass("unexpired, confirmed and undated bookings preserved");

    var repeats = await Task.WhenAll(processor.ProcessAsync(CancellationToken.None), processor.ProcessAsync(CancellationToken.None));
    Check(repeats.Sum() == 0 && await availabilities.CountDocumentsAsync(FilterDefinition<Availability>.Empty) == 1,
        "Repeated calls created duplicate slots.");
    Pass("repeated and concurrent local calls do not duplicate availability");

    var massageType = new MassageType
    {
        Id = expired.MassageTypeId, Name = "Integration test massage", DurationMinutes = 60, Active = true
    };
    await database.GetCollection<MassageType>("massagetypes").InsertOneAsync(massageType);
    await database.GetCollection<Masseur>("masseur").InsertOneAsync(new Masseur
    {
        UserId = expired.MasseurId, Active = true, MassageTypeIds = [massageType.Id!]
    });
    var bookingService = new AppointmentService(new MongoRepository<Appointment>(database), database);
    var booking = await bookingService.CreateAsync("another-customer", new CreateAppointmentRequest
    {
        MasseurId = expired.MasseurId, MassageTypeId = massageType.Id!, StartTime = expired.StartTime
    }, CancellationToken.None);
    Check(booking.Status == ServiceResultStatus.Success, "Released interval cannot be booked again: " + booking.Message);
    Check(await processor.ProcessAsync(CancellationToken.None) == 0
        && await availabilities.CountDocumentsAsync(x => x.Id == expired.Id) == 0,
        "Completed expiry re-created an interval consumed by a new booking.");
    Pass("released interval can be booked again and is not recreated by later cycles");

    var blocked = NewAppointment(expires: now.AddMinutes(-1));
    await appointments.InsertOneAsync(blocked);
    var confirm = await bookingService.ChangeStatusAsync(blocked.Id!, "confirmed", blocked.MasseurId, "masseur", CancellationToken.None);
    Check(confirm.Status == ServiceResultStatus.Conflict, "Already expired booking was confirmed before the worker cycle.");
    await processor.ProcessAsync(CancellationToken.None);
    Pass("expired booking cannot be confirmed between timer cycles");

    var validConfirmation = await bookingService.ChangeStatusAsync(future.Id!, "confirmed", future.MasseurId, "masseur", CancellationToken.None);
    Check(validConfirmation.Status == ServiceResultStatus.Success && (await Reload(future)).Status == "confirmed",
        "Valid confirmation was blocked by the concurrency filter.");
    Pass("a pending booking before its deadline can still be confirmed");

    var interrupted = NewAppointment(expires: now.AddMinutes(-1));
    await appointments.InsertOneAsync(interrupted);
    await database.RunCommandAsync<BsonDocument>(new BsonDocument
    {
        { "collMod", "availability" },
        { "validator", new BsonDocument("notes", new BsonDocument("$ne", "Lejart foglalasi idosav")) }
    });
    var failedAsExpected = false;
    try { await processor.ProcessAsync(CancellationToken.None); }
    catch (MongoWriteException) { failedAsExpected = true; }
    finally
    {
        await database.RunCommandAsync<BsonDocument>(new BsonDocument
            { { "collMod", "availability" }, { "validator", new BsonDocument() } });
    }
    var interruptedState = await Reload(interrupted);
    Check(failedAsExpected && interruptedState.Status == "cancelled" && interruptedState.ExpiryReleasePending,
        "Failed release must remain marked for recovery.");
    Check(await processor.ProcessAsync(CancellationToken.None) == 1, "Retry did not finish interrupted release.");
    Check(!(await Reload(interrupted)).ExpiryReleasePending
        && await availabilities.CountDocumentsAsync(x => x.Id == interrupted.Id) == 1, "Recovery did not release once.");
    Pass("real database write failure is recovered on the next cycle");

    // Simulate process interruption after the slot write but before clearing the marker.
    await appointments.UpdateOneAsync(x => x.Id == interrupted.Id,
        Builders<Appointment>.Update.Set(x => x.ExpiryReleasePending, true));
    await processor.ProcessAsync(CancellationToken.None);
    Check(await availabilities.CountDocumentsAsync(x => x.Id == interrupted.Id) == 1,
        "Retry after an already written slot duplicated it.");
    Pass("retry after a completed slot write keeps one availability");

    var releasing = NewAppointment("cancelled", now.AddMinutes(-1));
    releasing.ExpiryReleasePending = true;
    await appointments.InsertOneAsync(releasing);
    await availabilities.InsertOneAsync(new Availability
    {
        Id = releasing.Id, MasseurId = releasing.MasseurId, StartTime = releasing.StartTime,
        EndTime = releasing.EndTime, CreatedAt = now
    });
    var whileReleasing = await bookingService.CreateAsync("another-customer", new CreateAppointmentRequest
    {
        MasseurId = releasing.MasseurId, MassageTypeId = massageType.Id!, StartTime = releasing.StartTime
    }, CancellationToken.None);
    var whileConfirming = await bookingService.ChangeStatusAsync(releasing.Id!, "confirmed", releasing.MasseurId, "masseur", CancellationToken.None);
    var whileDeleting = await bookingService.DeleteAsync(releasing.Id!, releasing.MasseurId, "masseur", CancellationToken.None);
    var whileUpdating = await bookingService.UpdateAsync(releasing.Id!, new Appointment { Status = "confirmed" },
        releasing.MasseurId, "masseur", CancellationToken.None);
    var whileMoving = await bookingService.MoveAsync(releasing.Id!, new MoveAppointmentRequest { StartTime = releasing.StartTime.AddDays(1) },
        releasing.MasseurId, "masseur", CancellationToken.None);
    Check(whileReleasing.Status == ServiceResultStatus.Conflict && whileConfirming.Status == ServiceResultStatus.Conflict
        && whileDeleting.Status == ServiceResultStatus.Conflict && whileUpdating.Status == ServiceResultStatus.Conflict
        && whileMoving.Status == ServiceResultStatus.Conflict,
        "An unfinished release was booked, confirmed, modified or deleted.");
    await processor.ProcessAsync(CancellationToken.None);
    var afterReleasing = await bookingService.CreateAsync("another-customer", new CreateAppointmentRequest
    {
        MasseurId = releasing.MasseurId, MassageTypeId = massageType.Id!, StartTime = releasing.StartTime
    }, CancellationToken.None);
    Check(afterReleasing.Status == ServiceResultStatus.Success, "Completed release stayed blocked.");
    Pass("unfinished release blocks booking, confirmation, updates, moves and deletion until recovery completes");

    var autonomous = NewAppointment(expires: DateTime.UtcNow.AddSeconds(2));
    await appointments.InsertOneAsync(autonomous);
    using var worker = new AppointmentExpiryWorker(processor, options, NullLogger<AppointmentExpiryWorker>.Instance);
    await worker.StartAsync(CancellationToken.None);
    try
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < deadline)
        {
            var current = await Reload(autonomous);
            if (current.Status == "cancelled" && !current.ExpiryReleasePending) break;
            await Task.Delay(100);
        }
        var currentState = await Reload(autonomous);
        Check(currentState.Status == "cancelled" && !currentState.ExpiryReleasePending,
            "Worker did not process the booking without an HTTP request.");
    }
    finally { await worker.StopAsync(CancellationToken.None); }
    Pass("background worker releases a newly expired booking without HTTP traffic");
    Console.WriteLine($"PASS all {passed} MongoDB integration checks");
}
finally
{
    await client.DropDatabaseAsync(databaseName);
}
