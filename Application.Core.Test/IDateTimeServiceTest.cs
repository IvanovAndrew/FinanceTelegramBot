using System.Globalization;
using Application.Core.Services;

namespace Application.Core.Test;

public class IDateTimeServiceTest
{
    [Theory]
    [InlineData("2025-09")]
    [InlineData("2025.09")]
    public void ParseSeptember2025AsYearMonth(string input)
    {
        Create().TryParseMonth(input, out var yearMonth);
        Assert.Equal(9, yearMonth.Month);
        Assert.Equal(2025, yearMonth.Year);
    }
    
    private IDateTimeService Create() => new DateTimeServiceDefault();

    private class DateTimeServiceDefault : IDateTimeService
    {
        public CultureInfo CultureInfo => new CultureInfo("ru-RU");
        public DateOnly Today()
        {
            return DateOnly.FromDateTime(DateTime.Now);
        }

        public DateTime Now()
        {
            return DateTime.Now;
        }
    }
}