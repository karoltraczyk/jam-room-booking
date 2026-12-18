using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using JamRoomBooking.Api.Features.Rooms;

namespace JamRoomBooking.IntegrationTests;

public sealed class RoomEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // Same JSON settings as the API (enums as names).
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly HttpClient _client = factory.CreateClient();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Created_room_can_be_read_back()
    {
        var request = ValidRequest("Created room");

        var createResponse = await _client.PostAsJsonAsync("/rooms", request, Json, Ct);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<RoomResponse>(Json, Ct);
        Assert.NotNull(created);
        Assert.Equal($"/rooms/{created.Id}", createResponse.Headers.Location?.AbsolutePath);

        var fetched = await _client.GetFromJsonAsync<RoomResponse>(createResponse.Headers.Location, Json, Ct);
        Assert.NotNull(fetched);
        Assert.Equal(request.Name, fetched.Name);
        Assert.Equal(request.HourlyPrice, fetched.HourlyPrice);
        Assert.Equal(request.TimeZoneId, fetched.TimeZoneId);
        Assert.Equal(request.OpeningHours, fetched.OpeningHours);
    }

    [Fact]
    public async Task Room_list_contains_created_room()
    {
        var created = await CreateRoomAsync(ValidRequest("Listed room"));

        var rooms = await _client.GetFromJsonAsync<List<RoomResponse>>("/rooms", Json, Ct);

        Assert.NotNull(rooms);
        Assert.Contains(rooms, r => r.Id == created.Id);
    }

    [Fact]
    public async Task Update_replaces_room_data_and_opening_hours()
    {
        var created = await CreateRoomAsync(ValidRequest("Before update"));
        var update = ValidRequest("After update") with
        {
            HourlyPrice = 80m,
            OpeningHours = [new OpeningHoursDto(DayOfWeek.Saturday, 12, 24)],
        };

        var response = await _client.PutAsJsonAsync($"/rooms/{created.Id}", update, Json, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var fetched = await _client.GetFromJsonAsync<RoomResponse>($"/rooms/{created.Id}", Json, Ct);
        Assert.NotNull(fetched);
        Assert.Equal("After update", fetched.Name);
        Assert.Equal(80m, fetched.HourlyPrice);
        Assert.Equal(update.OpeningHours, fetched.OpeningHours);
    }

    [Fact]
    public async Task Getting_unknown_room_returns_404()
    {
        var response = await _client.GetAsync($"/rooms/{Guid.NewGuid()}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Updating_unknown_room_returns_404()
    {
        var response = await _client.PutAsJsonAsync($"/rooms/{Guid.NewGuid()}", ValidRequest("Ghost"), Json, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static RoomRequest ValidRequest(string name) => new(
        name,
        "Drum kit and two guitar amps",
        60m,
        "Europe/Warsaw",
        [
            new OpeningHoursDto(DayOfWeek.Monday, 16, 22),
            new OpeningHoursDto(DayOfWeek.Friday, 14, 24),
        ]);

    private async Task<RoomResponse> CreateRoomAsync(RoomRequest request)
    {
        var response = await _client.PostAsJsonAsync("/rooms", request, Json, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<RoomResponse>(Json, Ct))!;
    }
}
