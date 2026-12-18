namespace JamRoomBooking.Api.Features.Rooms;

/// <summary>A rehearsal room that bands can book by the hour.</summary>
public sealed class Room
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Name { get; set; }

    public string? Description { get; set; }

    /// <summary>Price for one hour, in PLN.</summary>
    public decimal HourlyPrice { get; set; }

    /// <summary>
    /// IANA time zone of the room, e.g. "Europe/Warsaw". Opening hours are local wall-clock
    /// times in this zone; points in time (slots, bookings) are stored in UTC.
    /// </summary>
    public required string TimeZoneId { get; set; }

    /// <summary>At most one entry per day of week. A day without an entry is a closed day.</summary>
    public List<OpeningHours> OpeningHours { get; set; } = [];
}

/// <summary>
/// Opening hours for one day of the week, in full local hours.
/// ClosesAtHour = 24 means "until midnight". Opening past midnight is not supported yet.
/// </summary>
public sealed class OpeningHours
{
    public DayOfWeek DayOfWeek { get; set; }

    public int OpensAtHour { get; set; }

    public int ClosesAtHour { get; set; }
}
