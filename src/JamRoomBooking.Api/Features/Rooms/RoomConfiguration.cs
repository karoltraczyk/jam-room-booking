using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JamRoomBooking.Api.Features.Rooms;

internal sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> room)
    {
        room.ToTable("Rooms", table =>
            table.HasCheckConstraint("CK_Rooms_HourlyPrice_Positive", "\"HourlyPrice\" > 0"));

        room.Property(r => r.Name).HasMaxLength(100);
        room.Property(r => r.Description).HasMaxLength(1000);
        room.Property(r => r.TimeZoneId).HasMaxLength(64);
        // numeric(10,2): exact decimal arithmetic for money, never floating point.
        room.Property(r => r.HourlyPrice).HasPrecision(10, 2);

        // Opening hours have no identity of their own: they are always loaded and saved with
        // their room, so they are an owned collection in a separate table.
        room.OwnsMany(r => r.OpeningHours, hours =>
        {
            hours.ToTable("RoomOpeningHours", table =>
                table.HasCheckConstraint(
                    "CK_RoomOpeningHours_ValidRange",
                    "\"OpensAtHour\" >= 0 AND \"OpensAtHour\" < \"ClosesAtHour\" AND \"ClosesAtHour\" <= 24"));
            hours.WithOwner().HasForeignKey("RoomId");
            // The composite key lets the database itself reject two entries for the same day.
            hours.HasKey("RoomId", nameof(OpeningHours.DayOfWeek));
        });
    }
}
