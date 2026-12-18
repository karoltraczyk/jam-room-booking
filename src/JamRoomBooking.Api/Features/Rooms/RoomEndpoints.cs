using JamRoomBooking.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace JamRoomBooking.Api.Features.Rooms;

public static class RoomEndpoints
{
    public static IEndpointRouteBuilder MapRoomEndpoints(this IEndpointRouteBuilder app)
    {
        var rooms = app.MapGroup("/rooms").WithTags("Rooms");

        rooms.MapGet("/", GetRooms);
        rooms.MapGet("/{id:guid}", GetRoom).WithName(nameof(GetRoom));
        rooms.MapPost("/", CreateRoom);
        rooms.MapPut("/{id:guid}", UpdateRoom);
        rooms.MapGet("/{id:guid}/slots", GetSlots);

        return app;
    }

    private static async Task<Ok<List<RoomResponse>>> GetRooms(AppDbContext db, CancellationToken ct)
    {
        // AsNoTracking: read-only query, so EF Core does not need to track changes.
        var rooms = await db.Rooms.AsNoTracking().OrderBy(r => r.Name).ToListAsync(ct);
        return TypedResults.Ok(rooms.Select(RoomResponse.From).ToList());
    }

    private static async Task<Results<Ok<RoomResponse>, NotFound>> GetRoom(Guid id, AppDbContext db, CancellationToken ct)
    {
        var room = await db.Rooms.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, ct);
        return room is null ? TypedResults.NotFound() : TypedResults.Ok(RoomResponse.From(room));
    }

    private static async Task<CreatedAtRoute<RoomResponse>> CreateRoom(RoomRequest request, AppDbContext db, CancellationToken ct)
    {
        var room = new Room { Name = request.Name, TimeZoneId = request.TimeZoneId };
        Apply(request, room);

        db.Rooms.Add(room);
        await db.SaveChangesAsync(ct);

        // 201 Created with a Location header pointing at GET /rooms/{id}.
        return TypedResults.CreatedAtRoute(RoomResponse.From(room), nameof(GetRoom), new { id = room.Id });
    }

    private static async Task<Results<Ok<RoomResponse>, NotFound>> UpdateRoom(
        Guid id, RoomRequest request, AppDbContext db, CancellationToken ct)
    {
        var room = await db.Rooms.SingleOrDefaultAsync(r => r.Id == id, ct);
        if (room is null)
        {
            return TypedResults.NotFound();
        }

        Apply(request, room);
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(RoomResponse.From(room));
    }

    /// <summary>Maximum number of days in one slots query, so a single request stays cheap.</summary>
    public const int MaxSlotRangeDays = 31;

    /// <summary>
    /// Free one-hour slots between two local dates of the room (both inclusive).
    /// For now "free" means inside opening hours and not in the past; bookings come next.
    /// </summary>
    private static async Task<Results<Ok<IReadOnlyList<Slot>>, NotFound, ValidationProblem>> GetSlots(
        Guid id, DateOnly from, DateOnly to, AppDbContext db, TimeProvider clock, CancellationToken ct)
    {
        if (to < from)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(to)] = ["'to' must not be earlier than 'from'."],
            });
        }

        if (to.DayNumber - from.DayNumber + 1 > MaxSlotRangeDays)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(to)] = [$"The range can cover at most {MaxSlotRangeDays} days."],
            });
        }

        var room = await db.Rooms.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, ct);
        if (room is null)
        {
            return TypedResults.NotFound();
        }

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(room.TimeZoneId);
        return TypedResults.Ok(SlotCalculator.GetSlots(room.OpeningHours, timeZone, from, to, clock.GetUtcNow()));
    }

    private static void Apply(RoomRequest request, Room room)
    {
        room.Name = request.Name;
        room.Description = request.Description;
        room.HourlyPrice = request.HourlyPrice;
        room.TimeZoneId = request.TimeZoneId;
        // PUT replaces the whole weekly schedule: EF Core deletes the old rows and inserts the new ones.
        room.OpeningHours = request.OpeningHours
            .Select(h => new OpeningHours { DayOfWeek = h.DayOfWeek, OpensAtHour = h.OpensAtHour, ClosesAtHour = h.ClosesAtHour })
            .ToList();
    }
}
