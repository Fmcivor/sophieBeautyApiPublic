namespace sophieBeautyApi
{
    public static class TimeZones
    {
        public static TimeZoneInfo Uk { get; } = TimeZoneInfo.FindSystemTimeZoneById(
            OperatingSystem.IsWindows() ? "GMT Standard Time" : "Europe/London");
    }
}
