using System.Text.Json.Serialization;
using JamRoomBooking.Api.Data;
using JamRoomBooking.Api.Features.Rooms;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Database")
    ?? throw new InvalidOperationException("Connection string 'Database' is not configured.");

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

// Reports Healthy only when the API can open a connection to PostgreSQL.
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();

// Enums as names in JSON ("Monday" instead of 1): readable and stable if the enum is reordered.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Built-in minimal API validation (.NET 10): checks DataAnnotations and IValidatableObject
// on request types and returns 400 ValidationProblem before the endpoint runs.
builder.Services.AddValidation();

var app = builder.Build();

// Bring the database schema up to date before serving requests. Simple and enough for
// Docker Compose, tests and a single-instance demo; a multi-instance production setup
// would run migrations as a separate deployment step (e.g. an EF Core migration bundle).
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

app.MapHealthChecks("/health");
app.MapRoomEndpoints();

app.Run();
