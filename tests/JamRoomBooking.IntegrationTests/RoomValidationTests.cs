using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using JamRoomBooking.Api.Features.Rooms;
using Microsoft.AspNetCore.Mvc;

namespace JamRoomBooking.IntegrationTests;

public sealed class RoomValidationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly RoomRequest Valid = new(
        "Room A", null, 60m, "Europe/Warsaw", [new OpeningHoursDto(DayOfWeek.Monday, 16, 22)]);

    private readonly HttpClient _client = factory.CreateClient();

    public static TheoryData<string, RoomRequest> InvalidRequests => new()
    {
        { "Name", Valid with { Name = "" } },
        { "Name", Valid with { Name = new string('x', 101) } },
        { "HourlyPrice", Valid with { HourlyPrice = 0m } },
        { "HourlyPrice", Valid with { HourlyPrice = -10m } },
        { "TimeZoneId", Valid with { TimeZoneId = "Mars/Olympus_Mons" } },
        { "OpeningHours", Valid with { OpeningHours = [new(DayOfWeek.Monday, 10, 12), new(DayOfWeek.Monday, 14, 16)] } },
        { "OpeningHours[0].OpensAtHour", Valid with { OpeningHours = [new(DayOfWeek.Monday, 20, 18)] } },
        { "OpeningHours[0].ClosesAtHour", Valid with { OpeningHours = [new(DayOfWeek.Monday, 20, 25)] } },
    };

    [Theory]
    [MemberData(nameof(InvalidRequests))]
    public async Task Invalid_room_is_rejected_with_validation_problem(string expectedField, RoomRequest request)
    {
        var response = await _client.PostAsJsonAsync("/rooms", request, Json, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(TestContext.Current.CancellationToken);
        Assert.NotNull(problem);
        Assert.Contains(expectedField, problem.Errors.Keys, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Update_is_validated_too()
    {
        var response = await _client.PutAsJsonAsync(
            $"/rooms/{Guid.NewGuid()}", Valid with { HourlyPrice = 0m }, Json, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
