using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using JamRoomBooking.Api.Features.Rooms;

namespace JamRoomBooking.IntegrationTests;

/// <summary>
/// End-to-end checks of GET /rooms/{id}/slots. The slot logic itself (DST, past slots)
/// is covered by unit tests; these use dates far in the future, so the real clock does not matter.
/// </summary>
public sealed class RoomSlotsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly HttpClient _client = factory.CreateClient();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Returns_slots_inside_opening_hours_in_room_local_time()
    {
        var roomId = await CreateRoomAsync([new OpeningHoursDto(DayOfWeek.Monday, 18, 20)]);

        // Monday 2035-01-08 to Sunday 2035-01-14: only Monday is open.
        var response = await _client.GetAsync($"/rooms/{roomId}/slots?from=2035-01-08&to=2035-01-14", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync(Ct);
        // The offset of the room's time zone is part of the response, not just UTC.
        Assert.Contains("\"start\":\"2035-01-08T18:00:00+01:00\"", json);
        var slots = JsonSerializer.Deserialize<List<Slot>>(json, Json);
        Assert.NotNull(slots);
        Assert.Equal(
            [new DateTimeOffset(2035, 1, 8, 18, 0, 0, TimeSpan.FromHours(1)), new DateTimeOffset(2035, 1, 8, 19, 0, 0, TimeSpan.FromHours(1))],
            slots.Select(s => s.Start));
    }

    [Fact]
    public async Task Unknown_room_returns_404()
    {
        var response = await _client.GetAsync($"/rooms/{Guid.NewGuid()}/slots?from=2035-01-08&to=2035-01-14", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("from=2035-01-14&to=2035-01-08")] // to before from
    [InlineData("from=2035-01-01&to=2035-02-01")] // 32 days
    [InlineData("from=2035-01-01")]               // missing to
    [InlineData("from=yesterday&to=2035-01-08")]  // not a date
    public async Task Invalid_range_returns_400(string query)
    {
        var roomId = await CreateRoomAsync([new OpeningHoursDto(DayOfWeek.Monday, 18, 20)]);

        var response = await _client.GetAsync($"/rooms/{roomId}/slots?{query}", Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<Guid> CreateRoomAsync(IReadOnlyList<OpeningHoursDto> openingHours)
    {
        var request = new RoomRequest("Slots room", null, 60m, "Europe/Warsaw", openingHours);
        var response = await _client.PostAsJsonAsync("/rooms", request, Json, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<RoomResponse>(Json, Ct))!.Id;
    }
}
