using JamRoomBooking.Api.Features.Rooms;

namespace JamRoomBooking.UnitTests;

public sealed class SlotCalculatorTests
{
    private static readonly TimeZoneInfo Warsaw = TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");

    // Monday 2027-01-11, winter time in Warsaw (UTC+01:00).
    private static readonly DateOnly WinterMonday = new(2027, 1, 11);

    // A "now" long before every date used below, so no slot is in the past.
    private static readonly DateTimeOffset LongAgo = new(2020, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Open_day_is_split_into_one_hour_slots_in_local_time()
    {
        var slots = SlotCalculator.GetSlots(
            [Open(DayOfWeek.Monday, 16, 19)], Warsaw, WinterMonday, WinterMonday, LongAgo);

        Assert.Equal(
            [
                new Slot(Local(2027, 1, 11, 16, 1), Local(2027, 1, 11, 17, 1)),
                new Slot(Local(2027, 1, 11, 17, 1), Local(2027, 1, 11, 18, 1)),
                new Slot(Local(2027, 1, 11, 18, 1), Local(2027, 1, 11, 19, 1)),
            ],
            slots);
        Assert.All(slots, s => Assert.Equal(TimeSpan.FromHours(1), s.Start.Offset));
    }

    [Fact]
    public void Closed_days_have_no_slots()
    {
        // Opening hours only on Monday; the range covers Tuesday to Sunday.
        var slots = SlotCalculator.GetSlots(
            [Open(DayOfWeek.Monday, 10, 20)], Warsaw, WinterMonday.AddDays(1), WinterMonday.AddDays(6), LongAgo);

        Assert.Empty(slots);
    }

    [Fact]
    public void Every_open_day_in_the_range_gets_slots()
    {
        var slots = SlotCalculator.GetSlots(
            [Open(DayOfWeek.Monday, 18, 20), Open(DayOfWeek.Wednesday, 10, 11)],
            Warsaw, WinterMonday, WinterMonday.AddDays(7), LongAgo);

        Assert.Equal(
            [Local(2027, 1, 11, 18, 1), Local(2027, 1, 11, 19, 1), Local(2027, 1, 13, 10, 1), Local(2027, 1, 18, 18, 1), Local(2027, 1, 18, 19, 1)],
            slots.Select(s => s.Start));
    }

    [Fact]
    public void Closing_at_24_means_the_last_slot_ends_at_midnight()
    {
        var slots = SlotCalculator.GetSlots(
            [Open(DayOfWeek.Monday, 22, 24)], Warsaw, WinterMonday, WinterMonday, LongAgo);

        Assert.Equal(2, slots.Count);
        Assert.Equal(Local(2027, 1, 12, 0, 1), slots[^1].End);
    }

    [Fact]
    public void Slots_that_already_started_are_skipped()
    {
        var now = new DateTimeOffset(2027, 1, 11, 17, 30, 0, TimeSpan.FromHours(1));

        var slots = SlotCalculator.GetSlots(
            [Open(DayOfWeek.Monday, 16, 20)], Warsaw, WinterMonday, WinterMonday, now);

        // 16:00 and 17:00 have started; 18:00 and 19:00 are still available.
        Assert.Equal([Local(2027, 1, 11, 18, 1), Local(2027, 1, 11, 19, 1)], slots.Select(s => s.Start));
    }

    [Fact]
    public void Day_when_clocks_go_forward_has_one_slot_less()
    {
        // Sunday 2027-03-28: in Warsaw 02:00 jumps to 03:00, so the local day has 23 hours.
        var day = new DateOnly(2027, 3, 28);

        var slots = SlotCalculator.GetSlots([Open(DayOfWeek.Sunday, 0, 24)], Warsaw, day, day, LongAgo);

        Assert.Equal(23, slots.Count);
        Assert.Equal(Local(2027, 3, 28, 1, 1), slots[1].Start);
        Assert.Equal(Local(2027, 3, 28, 3, 2), slots[2].Start); // 02:00 does not exist
        Assert.Equal(TimeSpan.FromHours(2), slots[2].Start.Offset);
        Assert.All(slots, s => Assert.Equal(TimeSpan.FromHours(1), s.End - s.Start));
    }

    [Fact]
    public void Day_when_clocks_go_back_has_one_slot_more()
    {
        // Sunday 2027-10-31: in Warsaw 03:00 goes back to 02:00, so the local day has 25 hours.
        var day = new DateOnly(2027, 10, 31);

        var slots = SlotCalculator.GetSlots([Open(DayOfWeek.Sunday, 0, 24)], Warsaw, day, day, LongAgo);

        Assert.Equal(25, slots.Count);
        // 02:00 happens twice: first in summer time (+02:00), then in winter time (+01:00).
        Assert.Equal(Local(2027, 10, 31, 2, 2), slots[2].Start);
        Assert.Equal(Local(2027, 10, 31, 2, 1), slots[3].Start);
        Assert.Equal((TimeSpan.FromHours(2), TimeSpan.FromHours(1)), (slots[2].Start.Offset, slots[3].Start.Offset));
    }

    [Fact]
    public void Evening_slots_on_a_normal_summer_day_use_summer_offset()
    {
        var day = new DateOnly(2027, 7, 5); // Monday, UTC+02:00

        var slots = SlotCalculator.GetSlots([Open(DayOfWeek.Monday, 20, 22)], Warsaw, day, day, LongAgo);

        Assert.Equal([Local(2027, 7, 5, 20, 2), Local(2027, 7, 5, 21, 2)], slots.Select(s => s.Start));
        Assert.All(slots, s => Assert.Equal(TimeSpan.FromHours(2), s.Start.Offset));
    }

    private static OpeningHours Open(DayOfWeek day, int opensAt, int closesAt) =>
        new() { DayOfWeek = day, OpensAtHour = opensAt, ClosesAtHour = closesAt };

    // Note: DateTimeOffset equality compares instants, not offsets, so tests that care about
    // the offset shown to the client assert it separately.
    private static DateTimeOffset Local(int year, int month, int day, int hour, int offsetHours) =>
        new(year, month, day, hour, 0, 0, TimeSpan.FromHours(offsetHours));
}
