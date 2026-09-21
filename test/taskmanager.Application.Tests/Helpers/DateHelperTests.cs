using taskmanager.Application.DTOs.RequestDto;
using taskmanager.Application.Helpers;
using Xunit;

namespace taskmanager.Application.Tests.Helpers
{
    public class DateHelperTests
    {
        private static readonly DateTime FixedNow = new(2026, 8, 15, 12, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void BuildDateRangeConfig_WhenYearSpecifiedWithoutMonth_ReturnsYearConfig()
        {
            var filter = new DashboardFilterDto { Year = 2025 };

            var config = DateHelper.BuildDateRangeConfig(filter, FixedNow);

            Assert.Equal(new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc), config.StartDateUtc);
            Assert.Equal(new DateTime(2025, 12, 31, 23, 59, 59, 999, DateTimeKind.Utc), config.EndDateUtc);
            Assert.Equal(DateHelper.MongoFormatMonthly, config.DateGroupingFormat);
            Assert.Equal(12, config.Buckets.Count);
            Assert.Equal("2025-01", config.Buckets[0].DateKey);
            Assert.Equal("Jan", config.Buckets[0].DisplayDate);
            Assert.Equal("2025-12", config.Buckets[11].DateKey);
            Assert.Equal("Dec", config.Buckets[11].DisplayDate);
        }

        [Fact]
        public void BuildDateRangeConfig_WhenMonthSpecified_ReturnsMonthDailyConfig()
        {
            var filter = new DashboardFilterDto { Year = 2026, Month = 2 };

            var config = DateHelper.BuildDateRangeConfig(filter, FixedNow);

            Assert.Equal(new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc), config.StartDateUtc);
            Assert.Equal(new DateTime(2026, 2, 28, 23, 59, 59, 999, DateTimeKind.Utc), config.EndDateUtc);
            Assert.Equal(DateHelper.MongoFormatDaily, config.DateGroupingFormat);
            Assert.Equal(28, config.Buckets.Count);
            Assert.Equal("2026-02-01", config.Buckets[0].DateKey);
            Assert.Equal("Feb 01", config.Buckets[0].DisplayDate);
            Assert.Equal("2026-02-28", config.Buckets[27].DateKey);
            Assert.Equal("Feb 28", config.Buckets[27].DisplayDate);
        }

        [Fact]
        public void BuildDateRangeConfig_WhenMonthSpecifiedWithoutYear_DefaultsToCurrentYear()
        {
            var filter = new DashboardFilterDto { Month = 8 };

            var config = DateHelper.BuildDateRangeConfig(filter, FixedNow);

            Assert.Equal(FixedNow.Year, config.StartDateUtc.Year);
            Assert.Equal(8, config.StartDateUtc.Month);
            Assert.Equal(31, config.Buckets.Count);
        }

        [Fact]
        public void BuildDateRangeConfig_WhenDaysIs365_ReturnsRolling12MonthsConfig()
        {
            var filter = new DashboardFilterDto { Days = 365 };

            var config = DateHelper.BuildDateRangeConfig(filter, FixedNow);

            Assert.Equal(DateHelper.MongoFormatMonthly, config.DateGroupingFormat);
            Assert.Equal(12, config.Buckets.Count);
            Assert.Equal("2026-08", config.Buckets[11].DateKey);
            Assert.Equal("Aug", config.Buckets[11].DisplayDate);
        }

        [Theory]
        [InlineData(7)]
        [InlineData(30)]
        [InlineData(90)]
        public void BuildDateRangeConfig_WhenDaysPreset_ReturnsDailyConfig(int days)
        {
            var filter = new DashboardFilterDto { Days = days };

            var config = DateHelper.BuildDateRangeConfig(filter, FixedNow);

            Assert.Equal(DateHelper.MongoFormatDaily, config.DateGroupingFormat);
            Assert.Equal(days, config.Buckets.Count);
            Assert.Equal(FixedNow.Date.ToString("yyyy-MM-dd"), config.Buckets[days - 1].DateKey);
        }

        [Fact]
        public void BuildDateRangeConfig_WhenFilterIsNull_DefaultsTo30Days()
        {
            var config = DateHelper.BuildDateRangeConfig(null, FixedNow);

            Assert.Equal(DateHelper.MongoFormatDaily, config.DateGroupingFormat);
            Assert.Equal(30, config.Buckets.Count);
            Assert.Equal(FixedNow.Date.ToString("yyyy-MM-dd"), config.Buckets[29].DateKey);
        }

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
