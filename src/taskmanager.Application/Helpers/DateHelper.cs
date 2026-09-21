using taskmanager.Application.DTOs.Common;
using taskmanager.Application.DTOs.RequestDto;

namespace taskmanager.Application.Helpers
{
    /// <summary>
    /// Generic helper providing reusable date range configuration, sequence generation,
    /// and date-to-bucket mapping methods for dashboard analytics, reporting, and metrics.
    /// </summary>
    public static class DateHelper
    {
        // ── Date Formatting Constants ──

        /// <summary>
        /// MongoDB $dateToString format for daily grouping ("%Y-%m-%d").
        /// </summary>
        public const string MongoFormatDaily = "%Y-%m-%d";

        /// <summary>
        /// MongoDB $dateToString format for monthly grouping ("%Y-%m").
        /// </summary>
        public const string MongoFormatMonthly = "%Y-%m";

        /// <summary>
        /// Standard ISO daily date key format ("yyyy-MM-dd").
        /// </summary>
        public const string DateKeyFormatDaily = "yyyy-MM-dd";

        /// <summary>
        /// Standard monthly date key format ("yyyy-MM").
        /// </summary>
        public const string DateKeyFormatMonthly = "yyyy-MM";

        /// <summary>
        /// Standard daily display date format ("MMM dd").
        /// </summary>
        public const string DisplayFormatDaily = "MMM dd";

        /// <summary>
        /// Standard monthly display date format ("MMM").
        /// </summary>
        public const string DisplayFormatMonthly = "MMM";

        /// <summary>
        /// Default rolling days window when no specific filter or days count is provided (30 days).
        /// </summary>
        public const int DefaultDays = 30;

        // ── High-Level Configuration Builders ──

        /// <summary>
        /// Builds date range configuration (start/end dates, MongoDB grouping format, and display buckets)
        /// based on standard dashboard filter parameters (Year, Month, Days).
        /// Defaults to 30 rolling days when no filter is provided.
        /// </summary>
        /// <param name="filter">The dashboard filter criteria (optional).</param>
        /// <param name="referenceNowUtc">Optional reference UTC timestamp (defaults to DateTime.UtcNow).</param>
        /// <returns>A fully-populated <see cref="DateRangeConfigDto"/>.</returns>
        public static DateRangeConfigDto BuildDateRangeConfig(DashboardFilterDto? filter, DateTime? referenceNowUtc = null)
        {
            var nowUtc = referenceNowUtc ?? DateTime.UtcNow;

            if (filter?.Year.HasValue == true && !filter.Month.HasValue)
            {
                return BuildYearConfig(filter.Year.Value, nowUtc);
            }

            if (filter?.Month.HasValue == true)
            {
                int year = filter.Year ?? nowUtc.Year;
                return BuildMonthConfig(year, filter.Month.Value, nowUtc);
            }

            if (filter != null && filter.Days == 365)
            {
                return BuildRollingMonthsConfig(12, nowUtc);
            }

            int days = (filter != null && filter.Days > 0) ? filter.Days : DefaultDays;
            return BuildRollingDaysConfig(days, nowUtc);
        }

        /// <summary>
        /// Builds a date range configuration for an entire calendar year (12 monthly intervals).
        /// </summary>
        public static DateRangeConfigDto BuildYearConfig(int year, DateTime? referenceNowUtc = null)
        {
            var nowUtc = referenceNowUtc ?? DateTime.UtcNow;
            return new DateRangeConfigDto
            {
                NowUtc = nowUtc,
                StartDateUtc = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                EndDateUtc = new DateTime(year, 12, 31, 23, 59, 59, 999, DateTimeKind.Utc),
                DateGroupingFormat = MongoFormatMonthly,
                Buckets = GenerateMonthlyBuckets(year)
            };
        }

        /// <summary>
        /// Builds a date range configuration for a specific month and year (daily intervals).
        /// </summary>
        public static DateRangeConfigDto BuildMonthConfig(int year, int month, DateTime? referenceNowUtc = null)
        {
            var nowUtc = referenceNowUtc ?? DateTime.UtcNow;
            month = Math.Clamp(month, 1, 12);
            int daysInMonth = DateTime.DaysInMonth(year, month);

            var startDateUtc = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDateUtc = new DateTime(year, month, daysInMonth, 23, 59, 59, 999, DateTimeKind.Utc);

            return new DateRangeConfigDto
            {
                NowUtc = nowUtc,
                StartDateUtc = startDateUtc,
                EndDateUtc = endDateUtc,
                DateGroupingFormat = MongoFormatDaily,
                Buckets = GenerateDailyBuckets(startDateUtc, endDateUtc)
            };
        }

        /// <summary>
        /// Builds a date range configuration for rolling months (e.g. past 12 months).
        /// </summary>
        public static DateRangeConfigDto BuildRollingMonthsConfig(int monthCount = 12, DateTime? referenceNowUtc = null)
        {
            var nowUtc = referenceNowUtc ?? DateTime.UtcNow;
            return new DateRangeConfigDto
            {
                NowUtc = nowUtc,
                StartDateUtc = nowUtc.Date.AddDays(-364),
                EndDateUtc = nowUtc.Date.AddDays(1).AddTicks(-1),
                DateGroupingFormat = MongoFormatMonthly,
                Buckets = GenerateRollingMonthlyBuckets(nowUtc, monthCount)
            };
        }

        /// <summary>
        /// Builds a date range configuration for rolling days (defaults to 30 days).
        /// </summary>
        public static DateRangeConfigDto BuildRollingDaysConfig(int days = DefaultDays, DateTime? referenceNowUtc = null)
        {
            var nowUtc = referenceNowUtc ?? DateTime.UtcNow;
            days = days > 0 ? days : DefaultDays;
            var startDateUtc = nowUtc.Date.AddDays(-(days - 1));
            var endDateUtc = nowUtc.Date.AddDays(1).AddTicks(-1);

            return new DateRangeConfigDto
            {
                NowUtc = nowUtc,
                StartDateUtc = startDateUtc,
                EndDateUtc = endDateUtc,
                DateGroupingFormat = MongoFormatDaily,
                Buckets = GenerateRollingDaysBuckets(nowUtc, days)
            };
        }

        // ── Reusable Date Mapping and Bucket Generation ──

        /// <summary>
        /// Generates 12 monthly date buckets for a specified year.
        /// </summary>
        public static List<DateBucketDto> GenerateMonthlyBuckets(int year, string keyFormat = DateKeyFormatMonthly, string displayFormat = DisplayFormatMonthly)
        {
            return GenerateMonthlySequence(year, d => MapToDateBucket(d, keyFormat, displayFormat));
        }

        /// <summary>
        /// Generates rolling monthly date buckets leading up to the reference date.
        /// </summary>
        public static List<DateBucketDto> GenerateRollingMonthlyBuckets(DateTime referenceDate, int monthCount = 12, string keyFormat = DateKeyFormatMonthly, string displayFormat = DisplayFormatMonthly)
        {
            var buckets = new List<DateBucketDto>(monthCount);
            for (int i = monthCount - 1; i >= 0; i--)
            {
                var mDate = referenceDate.AddMonths(-i);
                buckets.Add(MapToDateBucket(mDate, keyFormat, displayFormat));
            }
            return buckets;
        }

        /// <summary>
        /// Generates daily date buckets between the specified start and end dates (inclusive).
        /// </summary>
        public static List<DateBucketDto> GenerateDailyBuckets(DateTime startDate, DateTime endDate, string keyFormat = DateKeyFormatDaily, string displayFormat = DisplayFormatDaily)
        {
            return GenerateDailySequence(startDate, endDate, d => MapToDateBucket(d, keyFormat, displayFormat));
        }

        /// <summary>
        /// Generates daily date buckets for the last N days leading up to the reference date.
        /// </summary>
        public static List<DateBucketDto> GenerateRollingDaysBuckets(DateTime referenceDate, int days, string keyFormat = DateKeyFormatDaily, string displayFormat = DisplayFormatDaily)
        {
            var buckets = new List<DateBucketDto>(days);
            for (int i = days - 1; i >= 0; i--)
            {
                var day = referenceDate.Date.AddDays(-i);
                buckets.Add(MapToDateBucket(day, keyFormat, displayFormat));
            }
            return buckets;
        }

        /// <summary>
        /// Maps a <see cref="DateTime"/> to a <see cref="DateBucketDto"/> with customizable key and display formats.
        /// </summary>
        public static DateBucketDto MapToDateBucket(DateTime date, string keyFormat = DateKeyFormatDaily, string displayFormat = DisplayFormatDaily)
        {
            return new DateBucketDto
            {
                DateKey = date.ToString(keyFormat),
                DisplayDate = date.ToString(displayFormat)
            };
        }

        // ── Generic Sequence Generators ──

        /// <summary>
        /// Generates a mapped sequence of items of type <typeparamref name="T"/> for every day between start and end date (inclusive).
        /// </summary>
        public static List<T> GenerateDailySequence<T>(DateTime startDate, DateTime endDate, Func<DateTime, T> mapper)
        {
            if (mapper == null) throw new ArgumentNullException(nameof(mapper));

            var result = new List<T>();
            var current = startDate.Date;
            var end = endDate.Date;

            while (current <= end)
            {
                result.Add(mapper(current));
                current = current.AddDays(1);
            }

            return result;
        }

        /// <summary>
        /// Generates a mapped sequence of items of type <typeparamref name="T"/> for each month (1..12) in a given year.
        /// </summary>
        public static List<T> GenerateMonthlySequence<T>(int year, Func<DateTime, T> mapper)
        {
            if (mapper == null) throw new ArgumentNullException(nameof(mapper));

            var result = new List<T>(12);
            for (int m = 1; m <= 12; m++)
            {
                result.Add(mapper(new DateTime(year, m, 1)));
            }

            return result;
        }
    }
}
