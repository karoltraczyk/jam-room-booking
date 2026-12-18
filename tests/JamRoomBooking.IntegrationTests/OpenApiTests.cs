using System.Net;

namespace JamRoomBooking.IntegrationTests;

public sealed class OpenApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task OpenApi_document_describes_rooms_endpoints()
    {
        using var client = factory.CreateClient();

        var document = await client.GetStringAsync("/openapi/v1.json", TestContext.Current.CancellationToken);

        Assert.Contains("\"/rooms\"", document);
        Assert.Contains("\"/rooms/{id}\"", document);
    }

    [Fact]
    public async Task Swagger_ui_is_served()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/swagger/index.html", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
