namespace sophieBeautyApi
{
    public static class TimeZones
    {
        public static TimeZoneInfo Uk { get; } = TimeZoneInfo.FindSystemTimeZoneById(
            OperatingSystem.IsWindows() ? "GMT Standard Time" : "Europe/London");

        public static (DateTime StartUtc, DateTime EndUtc) GetUtcRangeForUkDate(DateTime ukDate)
        {
            var ukStart = DateTime.SpecifyKind(ukDate.Date, DateTimeKind.Unspecified);
            var ukEnd = ukStart.AddDays(1);

            return (
                TimeZoneInfo.ConvertTimeToUtc(ukStart, Uk),
                TimeZoneInfo.ConvertTimeToUtc(ukEnd, Uk));
        }
    }
}
