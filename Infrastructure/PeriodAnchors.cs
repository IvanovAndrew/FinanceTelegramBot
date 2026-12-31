using Domain;
using Domain.Services;
using Microsoft.Extensions.Options;

namespace Infrastructure;

/// <summary>One entry of the "PeriodAnchors" section of appsettings.</summary>
public class PeriodAnchorSetting
{
    public string Currency { get; set; } = "";
    public string[] Categories { get; set; } = [];
    public int PaymentDay { get; set; } = 1;

    /// <summary>"next", "prev" or "none" (default): where to move the payday when it falls on a day off.</summary>
    public string ShiftWhenHoliday { get; set; } = "none";
}

public class PeriodAnchorProvider(IOptions<List<PeriodAnchorSetting>> options) : IPeriodAnchorProvider
{
    public PeriodAnchor? GetAnchor(Currency currency)
    {
        var setting = options.Value.FirstOrDefault(s =>
            string.Equals(s.Currency, currency.Name, StringComparison.OrdinalIgnoreCase));

        if (setting is null || setting.Categories.Length == 0)
            return null;

        var shift = setting.ShiftWhenHoliday.ToLowerInvariant() switch
        {
            "next" => HolidayShift.Next,
            "prev" or "previous" => HolidayShift.Previous,
            _ => HolidayShift.None,
        };

        return new PeriodAnchor(setting.Categories, setting.PaymentDay, shift);
    }
}

/// <summary>Weekends and the holidays from <see cref="SalarySettings"/>.</summary>
public class WorkingDayCalendar(IOptions<SalarySettings> options) : IWorkingDayCalendar
{
    public bool IsWorkingDay(DateOnly day) =>
        day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)
        && !options.Value.Holidays.Any(h => h.Month == day.Month && h.Day == day.Day);
}
