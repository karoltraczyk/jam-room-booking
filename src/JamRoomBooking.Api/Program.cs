using JamRoomBooking.Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Database")
    ?? throw new InvalidOperationException("Connection string 'Database' is not configured.");

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

// Reports Healthy only when the API can open a connection to PostgreSQL.
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();

var app = builder.Build();

// Bring the database schema up to date before serving requests. Simple and enough for
// Docker Compose, tests and a single-instance demo; a multi-instance production setup
// would run migrations as a separate deployment step (e.g. an EF Core migration bundle).
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

app.MapHealthChecks("/health");

app.Run();
