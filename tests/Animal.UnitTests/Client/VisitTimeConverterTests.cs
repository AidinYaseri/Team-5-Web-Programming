using Animal.Client.Services;

namespace Animal.UnitTests.Client
{
    // The booking form runs on the server; these checks make sure the visitor's time zone, not the server's,
    // decides how the selected time is stored and whether it is still in the future.
    public class VisitTimeConverterTests
    {
        private static readonly TimeZoneInfo Toronto = VisitTimeConverter.FindTimeZone("America/Toronto");

        [Fact]
        public void FindTimeZone_KnownIanaId_ReturnsThatZone()
        {
            Assert.NotEqual(TimeZoneInfo.Utc, Toronto);
            Assert.Equal(TimeSpan.FromHours(-5), Toronto.GetUtcOffset(new DateTime(2027, 1, 15, 12, 0, 0, DateTimeKind.Utc)));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Not/AZone")]
        public void FindTimeZone_MissingOrUnknown_FallsBackToUtc(string? id)
        {
            Assert.Equal(TimeZoneInfo.Utc, VisitTimeConverter.FindTimeZone(id));
        }

        [Fact]
        public void TryConvertToUtc_TorontoTwoPmInJanuary_Stores1900Utc()
        {
            var now = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

            var ok = VisitTimeConverter.TryConvertToUtc(new DateTime(2027, 1, 15, 14, 0, 0), Toronto, now, out var utc, out var error);

            Assert.True(ok);
            Assert.Null(error);
            Assert.Equal(new DateTime(2027, 1, 15, 19, 0, 0), utc);
        }

        [Fact]
        public void TryConvertToUtc_IgnoresTheKindTheInputArrivedWith()
        {
            var now = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

            VisitTimeConverter.TryConvertToUtc(new DateTime(2027, 1, 15, 14, 0, 0, DateTimeKind.Local), Toronto, now, out var utc, out _);

            Assert.Equal(new DateTime(2027, 1, 15, 19, 0, 0), utc);
        }

        [Fact]
        public void TryConvertToUtc_TimeAlreadyPassedInVisitorZone_IsRejected()
        {
            // 15:00 UTC is 10:00 in Toronto, so 09:30 Toronto has already passed for the visitor.
            var now = new DateTimeOffset(2027, 1, 15, 15, 0, 0, TimeSpan.Zero);

            var ok = VisitTimeConverter.TryConvertToUtc(new DateTime(2027, 1, 15, 9, 30, 0), Toronto, now, out var utc, out var error);

            Assert.False(ok);
            Assert.Equal(VisitTimeConverter.PastTimeMessage, error);
            Assert.Equal(default, utc);
        }

        [Fact]
        public void TryConvertToUtc_StillFutureForVisitorBehindServer_IsAccepted()
        {
            // 23:00 UTC is 18:00 in Toronto. A UTC server would wrongly reject 20:00; for the visitor it is still ahead.
            var now = new DateTimeOffset(2027, 1, 15, 23, 0, 0, TimeSpan.Zero);

            var ok = VisitTimeConverter.TryConvertToUtc(new DateTime(2027, 1, 15, 20, 0, 0), Toronto, now, out var utc, out _);

            Assert.True(ok);
            Assert.Equal(new DateTime(2027, 1, 16, 1, 0, 0), utc);
        }

        [Fact]
        public void TryConvertToUtc_TimeSkippedByDaylightSaving_IsRejected()
        {
            var now = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

            // Clocks in Toronto jump from 02:00 to 03:00 on 14 March 2027.
            var ok = VisitTimeConverter.TryConvertToUtc(new DateTime(2027, 3, 14, 2, 30, 0), Toronto, now, out _, out var error);

            Assert.False(ok);
            Assert.Equal(VisitTimeConverter.InvalidTimeMessage, error);
        }
    }
}
