using Microsoft.EntityFrameworkCore;

namespace JamRoomBooking.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
}
