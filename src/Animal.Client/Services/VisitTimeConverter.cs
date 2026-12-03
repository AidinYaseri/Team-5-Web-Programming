namespace Animal.Client.Services
{
    // Turns the date and time a visitor picked on the booking form into UTC.
    // The form runs on the server, so the server's own clock and time zone must never be used to read the
    // value: it is interpreted in the visitor's time zone (taken from the browser) and checked against "now"
    // in that same zone.
    public static class VisitTimeConverter
    {
        public const string PastTimeMessage = "Choose a date and time in the future.";
        public const string InvalidTimeMessage = "That time doesn't exist in your time zone (clocks change). Choose another time.";

        // Finds a time zone from an IANA id such as "America/Toronto". Falls back to UTC when the id is
        // missing or unknown, so the form always shows which zone it is using.
        public static TimeZoneInfo FindTimeZone(string? timeZoneId)
        {
            if (!string.IsNullOrWhiteSpace(timeZoneId) &&
                TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId.Trim(), out var zone))
            {
                return zone;
            }

            return TimeZoneInfo.Utc;
        }

        // Returns true and the UTC instant when the selected wall-clock time is valid and still in the future
        // in the given zone. Otherwise returns false with a message for the visitor.
        public static bool TryConvertToUtc(
            DateTime selected,
            TimeZoneInfo timeZone,
            DateTimeOffset now,
            out DateTime utc,
            out string? error)
        {
            utc = default;
            var wallClock = DateTime.SpecifyKind(selected, DateTimeKind.Unspecified);

            if (timeZone.IsInvalidTime(wallClock))
            {
                error = InvalidTimeMessage;
                return false;
            }

            utc = TimeZoneInfo.ConvertTimeToUtc(wallClock, timeZone);
            if (utc <= now.UtcDateTime)
            {
                utc = default;
                error = PastTimeMessage;
                return false;
            }

            error = null;
            return true;
        }
    }
}
