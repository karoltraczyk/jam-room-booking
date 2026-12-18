using System.ComponentModel.DataAnnotations;

namespace JamRoomBooking.Api.Features.Rooms;

// Request and response shapes of the rooms API. They are separate from the Room entity, so the
// database model can change without breaking API clients (and clients cannot set e.g. the Id).
// Validation runs automatically before the endpoint (AddValidation in Program.cs) and returns
// 400 with a ValidationProblem body listing every invalid field.

public sealed record OpeningHoursDto(
    [property: EnumDataType(typeof(DayOfWeek))] DayOfWeek DayOfWeek,
    [property: Range(0, 23)] int OpensAtHour,
    [property: Range(1, 24)] int ClosesAtHour) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (OpensAtHour >= ClosesAtHour)
        {
            yield return new ValidationResult(
                "Opening hour must be earlier than closing hour. Opening past midnight is not supported.",
                [nameof(OpensAtHour), nameof(ClosesAtHour)]);
        }
    }
}

public sealed record RoomRequest(
    [property: Required, StringLength(100)] string Name,
    [property: StringLength(1000)] string? Description,
    [property: Range(typeof(decimal), "0.01", "10000")] decimal HourlyPrice,
    [property: Required, StringLength(64)] string TimeZoneId,
    [property: Required] IReadOnlyList<OpeningHoursDto> OpeningHours) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrEmpty(TimeZoneId) && !TimeZoneInfo.TryFindSystemTimeZoneById(TimeZoneId, out _))
        {
            yield return new ValidationResult(
                $"'{TimeZoneId}' is not a known time zone. Use an IANA id such as 'Europe/Warsaw'.",
                [nameof(TimeZoneId)]);
        }

        if (OpeningHours is not null && OpeningHours.DistinctBy(h => h.DayOfWeek).Count() != OpeningHours.Count)
        {
            yield return new ValidationResult(
                "Each day of the week can appear at most once.",
                [nameof(OpeningHours)]);
        }
    }
}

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
