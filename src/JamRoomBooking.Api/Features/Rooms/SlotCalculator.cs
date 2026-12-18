namespace JamRoomBooking.Api.Features.Rooms;

/// <summary>A one-hour slot. Start and End carry the room's local UTC offset.</summary>
public sealed record Slot(DateTimeOffset Start, DateTimeOffset End);

/// <summary>
/// Turns a room's weekly opening hours into concrete one-hour slots.
/// Pure logic (no database, no clock), so it is easy to unit test.
/// </summary>
public static class SlotCalculator
{
    private static readonly TimeSpan SlotLength = TimeSpan.FromHours(1);

    /// <param name="from">First local date in the room's time zone (inclusive).</param>
    /// <param name="to">Last local date in the room's time zone (inclusive).</param>
    /// <param name="now">Current time; slots that have already started are skipped.</param>
    public static IReadOnlyList<Slot> GetSlots(
        IEnumerable<OpeningHours> openingHours,
        TimeZoneInfo timeZone,
        DateOnly from,
        DateOnly to,
        DateTimeOffset now)
    {
        var hoursByDay = openingHours.ToDictionary(h => h.DayOfWeek);
        var slots = new List<Slot>();

        for (var date = from; date <= to; date = date.AddDays(1))
        {
            if (!hoursByDay.TryGetValue(date.DayOfWeek, out var hours))
            {
                continue; // closed that day
            }

            // Opening hours are local wall-clock times, but we step through the day in UTC.
            // On a DST change day the local day is 23 or 25 hours long, and stepping in UTC
            // yields exactly the hours that really exist: one slot fewer or one slot more.
            var openUtc = ToUtc(date, hours.OpensAtHour, timeZone);
            var closeUtc = ToUtc(date, hours.ClosesAtHour, timeZone);

            for (var start = openUtc; start + SlotLength <= closeUtc; start += SlotLength)
            {
                if (start < now)
                {
                    continue;
                }

                slots.Add(new Slot(
                    TimeZoneInfo.ConvertTime(start, timeZone),
                    TimeZoneInfo.ConvertTime(start + SlotLength, timeZone)));
            }
        }

        return slots;
    }

    private static DateTimeOffset ToUtc(DateOnly date, int hour, TimeZoneInfo timeZone)
    {
        // hour = 24 gives midnight at the start of the next day.
        var local = date.ToDateTime(TimeOnly.MinValue).AddHours(hour);

        // A local time inside the spring-forward gap (e.g. 02:00 in Warsaw on the last Sunday
        // of March) does not exist; the room effectively opens at the first hour that does.
        while (timeZone.IsInvalidTime(local))
        {
            local = local.AddHours(1);
        }

        // For an ambiguous time (the repeated hour in autumn) .NET picks standard time.
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, timeZone), TimeSpan.Zero);
    }
}
