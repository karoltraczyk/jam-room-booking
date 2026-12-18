using JamRoomBooking.Api.Data;
using JamRoomBooking.Api.Features.Rooms;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace JamRoomBooking.IntegrationTests;

/// <summary>
/// Checks the rules the database enforces on its own, independently of API validation.
/// They are the last line of defence if a bug ever lets invalid data past the API.
/// </summary>
public sealed class RoomPersistenceTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Room_with_opening_hours_is_saved_and_loaded()
    {
        var room = NewRoom();
        room.OpeningHours.Add(new OpeningHours { DayOfWeek = DayOfWeek.Monday, OpensAtHour = 10, ClosesAtHour = 24 });

        await SaveAsync(room);

        await using var scope = factory.Services.CreateAsyncScope();
        var loaded = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Rooms
            .SingleAsync(r => r.Id == room.Id, TestContext.Current.CancellationToken);
        Assert.Equal(49.99m, loaded.HourlyPrice);
        var hours = Assert.Single(loaded.OpeningHours);
        Assert.Equal((DayOfWeek.Monday, 10, 24), (hours.DayOfWeek, hours.OpensAtHour, hours.ClosesAtHour));
    }

    [Fact]
    public async Task Database_rejects_two_opening_hours_for_the_same_day()
    {
        var room = NewRoom();
        room.OpeningHours.Add(new OpeningHours { DayOfWeek = DayOfWeek.Monday, OpensAtHour = 10, ClosesAtHour = 14 });
        room.OpeningHours.Add(new OpeningHours { DayOfWeek = DayOfWeek.Monday, OpensAtHour = 16, ClosesAtHour = 20 });

        // EF Core already notices the duplicate key in its change tracker, before the database does.
        await Assert.ThrowsAnyAsync<InvalidOperationException>(() => SaveAsync(room));
    }

    [Theory]
    [InlineData(10, 10)]
    [InlineData(18, 12)]
    [InlineData(10, 25)]
    [InlineData(-1, 5)]
    public async Task Database_rejects_invalid_opening_hours(int opensAt, int closesAt)
    {
        var room = NewRoom();
        room.OpeningHours.Add(new OpeningHours { DayOfWeek = DayOfWeek.Friday, OpensAtHour = opensAt, ClosesAtHour = closesAt });

        await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync(room));
    }

    [Fact]
    public async Task Database_rejects_non_positive_price()
    {
        var room = NewRoom();
        room.HourlyPrice = 0;

        await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync(room));
    }

    private static Room NewRoom() => new()
    {
        Name = "Room A",
        HourlyPrice = 49.99m,
        TimeZoneId = "Europe/Warsaw",
    };

    private async Task SaveAsync(Room room)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Rooms.Add(room);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}
