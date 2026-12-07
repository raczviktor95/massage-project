using MassageProject.Api.Models;
using MassageProject.Api.Services;
using Xunit;

namespace MassageProject.UnitTests;

public class BookingAvailabilityTests
{
    private static readonly DateTime TenAm = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(0, 60, true)]     // Exact fit
    [InlineData(10, 30, true)]    // Entirely inside
    [InlineData(0, 30, true)]     // Starts at opening
    [InlineData(30, 30, true)]    // Ends at closing
    [InlineData(30, 60, false)]   // Ends after closing
    [InlineData(-1, 60, false)]   // Starts before opening
    [InlineData(-30, 30, false)]  // Ends exactly at opening
    [InlineData(60, 30, false)]   // Starts exactly at closing
    public void Booking_must_fit_inside_the_available_hour(int offsetMinutes, int durationMinutes, bool expected)
    {
        var slot = new Availability { MasseurId = "anna", StartTime = TenAm, EndTime = TenAm.AddHours(1) };
        var start = TenAm.AddMinutes(offsetMinutes);
        var matches = BookingAvailability.Covering("anna", start, start.AddMinutes(durationMinutes)).Compile();

        Assert.Equal(expected, matches(slot));
    }

    [Fact]
    public void Another_masseurs_slot_cannot_cover_the_booking()
    {
        var slot = new Availability { MasseurId = "bela", StartTime = TenAm, EndTime = TenAm.AddHours(1) };
        var matches = BookingAvailability.Covering("anna", TenAm, TenAm.AddHours(1)).Compile();

        Assert.False(matches(slot));
    }
}
