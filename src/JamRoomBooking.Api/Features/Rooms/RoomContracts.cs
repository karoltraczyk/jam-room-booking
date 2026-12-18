namespace JamRoomBooking.Api.Features.Rooms;

// Request and response shapes of the rooms API. They are separate from the Room entity, so the
// database model can change without breaking API clients (and clients cannot set e.g. the Id).

public sealed record OpeningHoursDto(DayOfWeek DayOfWeek, int OpensAtHour, int ClosesAtHour);

public sealed record RoomRequest(
    string Name,
    string? Description,
    decimal HourlyPrice,
    string TimeZoneId,
    IReadOnlyList<OpeningHoursDto> OpeningHours);

public sealed record RoomResponse(
    Guid Id,
    string Name,
    string? Description,
    decimal HourlyPrice,
    string TimeZoneId,
    IReadOnlyList<OpeningHoursDto> OpeningHours)
{
    public static RoomResponse From(Room room) => new(
        room.Id,
        room.Name,
        room.Description,
        room.HourlyPrice,
        room.TimeZoneId,
        room.OpeningHours
            .OrderBy(h => h.DayOfWeek)
            .Select(h => new OpeningHoursDto(h.DayOfWeek, h.OpensAtHour, h.ClosesAtHour))
            .ToList());
}
