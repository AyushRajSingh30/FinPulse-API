using FinPulse.Application.DTOs.RequestDto;
using FinPulse.Application.Helpers;
using Xunit;

namespace FinPulse.Application.Tests.Helpers
{
    public class DateHelperTests
    {
        private static readonly DateTime FixedNow = new(2026, 8, 15, 12, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void GenerateDailySequence_WithCustomMapper_ProducesExpectedValues()
        {
            var start = new DateTime(2026, 1, 1);
            var end = new DateTime(2026, 1, 5);

            var result = DateHelper.GenerateDailySequence(start, end, d => d.Day);

            Assert.Equal(new[] { 1, 2, 3, 4, 5 }, result);
        }

        [Fact]
        public void GenerateMonthlySequence_WithCustomMapper_Produces12Items()
        {
            var result = DateHelper.GenerateMonthlySequence(2026, d => d.Month);

            Assert.Equal(12, result.Count);
            Assert.Equal(1, result[0]);
            Assert.Equal(12, result[11]);
        }

        [Fact]
        public void MapToDateBucket_MapsCorrectly()
        {
            var dt = new DateTime(2026, 8, 15);

            var bucket = DateHelper.MapToDateBucket(dt);

            Assert.Equal("2026-08-15", bucket.DateKey);
            Assert.Equal("Aug 15", bucket.DisplayDate);
        }
    }
}
