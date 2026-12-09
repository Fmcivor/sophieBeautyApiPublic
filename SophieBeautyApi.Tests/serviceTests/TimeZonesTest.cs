using sophieBeautyApi;

public class TimeZonesTests
{
    [Fact]
    public void GetUtcRangeForUkDate_WinterDay_UsesUtcMidnightBounds()
    {
        AssertUtcRange(
            new DateTime(2026, 1, 15),
            Utc(2026, 1, 15, 0),
            Utc(2026, 1, 16, 0));
    }

    [Fact]
    public void GetUtcRangeForUkDate_SummerDay_ShiftsBoundsByOneHour()
    {
        AssertUtcRange(
            new DateTime(2026, 7, 15),
            Utc(2026, 7, 14, 23),
            Utc(2026, 7, 15, 23));
    }

    [Fact]
    public void GetUtcRangeForUkDate_SpringClockChange_Covers23Hours()
    {
        var (startUtc, endUtc) = AssertUtcRange(
            new DateTime(2026, 3, 29),
            Utc(2026, 3, 29, 0),
            Utc(2026, 3, 29, 23));

        Assert.Equal(TimeSpan.FromHours(23), endUtc - startUtc);
    }

    [Fact]
    public void GetUtcRangeForUkDate_AutumnClockChange_Covers25Hours()
    {
        var (startUtc, endUtc) = AssertUtcRange(
            new DateTime(2026, 10, 25),
            Utc(2026, 10, 24, 23),
            Utc(2026, 10, 26, 0));

        Assert.Equal(TimeSpan.FromHours(25), endUtc - startUtc);
    }

    private static (DateTime StartUtc, DateTime EndUtc) AssertUtcRange(
        DateTime ukDate,
        DateTime expectedStartUtc,
        DateTime expectedEndUtc)
    {
        var (startUtc, endUtc) = TimeZones.GetUtcRangeForUkDate(ukDate);

        Assert.Equal(expectedStartUtc, startUtc);
        Assert.Equal(expectedEndUtc, endUtc);
        Assert.Equal(DateTimeKind.Utc, startUtc.Kind);
        Assert.Equal(DateTimeKind.Utc, endUtc.Kind);

        return (startUtc, endUtc);
    }

    private static DateTime Utc(int year, int month, int day, int hour) =>
        new(year, month, day, hour, 0, 0, DateTimeKind.Utc);
}
