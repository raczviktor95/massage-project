using System.Linq.Expressions;
using MassageProject.Api.Models;

namespace MassageProject.Api.Services;

public static class BookingAvailability
{
    public static Expression<Func<Availability, bool>> Covering(string masseurId, DateTime start, DateTime end) =>
        slot => slot.MasseurId == masseurId && slot.StartTime <= start && slot.EndTime >= end;
}
