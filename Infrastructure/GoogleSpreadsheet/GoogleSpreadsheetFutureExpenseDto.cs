using System.Globalization;
using Domain;
using Domain.Services;
using Microsoft.Extensions.Logging;

namespace Infrastructure.GoogleSpreadsheet;

[Serializable]
public class GoogleSpreadsheetFutureExpenseDto
{
    public string Name { get; set; }
    public string Category { get; set; }
    public string? Subcategory { get; set; }
    public string? Shop { get; set; }
    public string Frequency { get; set; }
    public string? Day { get; set; }
    public string Way { get; set; }
    public decimal? Amount { get; set; }
    public string Currency { get; set; }

    private static readonly string[] OnceDateFormats = { "dd.MM.yyyy", "yyyy-MM-dd" };

    public static RecurringExpenseDefinition ToRecurringExpenseDefinition(
        GoogleSpreadsheetFutureExpenseDto dto, ILogger<IGoogleSpreadsheetService> logger)
    {
        var category = Categories.Outcome.GetCategory(dto.Category)
            ?? throw new FormatException($"[{dto.Name}] категория '{dto.Category}' не найдена");

        var subcategory = category.Sub(dto.Subcategory);
        if (category.Subcategories.Any() && subcategory == null)
        {
            logger.LogWarning("[{Name}] подкатегория '{Sub}' в категории '{Category}' не найдена",
                dto.Name, dto.Subcategory, dto.Category);
        }

        return new RecurringExpenseDefinition(
            dto.Name,
            category,
            subcategory,
            Domain.Shop.Create(dto.Shop),
            ParseSchedule(dto.Name, dto.Frequency, dto.Day),
            ParseAmountRule(dto)
        );
    }

    private static AmountRule ParseAmountRule(GoogleSpreadsheetFutureExpenseDto dto)
    {
        var currency = Domain.Currency.Parse(dto.Currency);

        return dto.Way.Replace(" ", "").ToLowerInvariant() switch
        {
            "fixed" when dto.Amount is { } amount =>
                new AmountRule.Fixed(new Money { Amount = amount, Currency = currency }),
            "fixed" =>
                throw new FormatException($"[{dto.Name}] способ 'Fixed', но сумма не указана"),
            "priorperiod" =>
                new AmountRule.PriorPeriod(currency),
            _ => throw new FormatException($"[{dto.Name}] неизвестный способ суммы '{dto.Way}'")
        };
    }

    private static Schedule ParseSchedule(string name, string frequency, string? day)
    {
        day = day?.Trim();

        return frequency.Trim().ToLowerInvariant() switch
        {
            "monthly"  => new Schedule.Monthly(ParseMonthDay(name, day)),
            "weekly"   => new Schedule.Weekly(ParseDayOfWeek(name, day)),
            "biweekly" => new Schedule.Biweekly(ParseDayOfWeek(name, day), Anchor: null), // todo: колонки с опорной датой пока нет
            "once"     => new Schedule.Once(ParseDate(name, day)),
            _ => throw new FormatException($"[{name}] неизвестная частота '{frequency}'")
        };
    }

    private static MonthDay ParseMonthDay(string name, string? day)
    {
        if (string.IsNullOrEmpty(day))
            return new MonthDay.Unspecified();

        if (day.Equals("Last day", StringComparison.OrdinalIgnoreCase))
            return new MonthDay.Last();

        if (int.TryParse(day, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n is >= 1 and <= 31)
            return new MonthDay.Fixed(n);

        throw new FormatException($"[{name}] не удалось разобрать день месяца '{day}'");
    }

    private static DayOfWeek? ParseDayOfWeek(string name, string? day)
    {
        if (string.IsNullOrEmpty(day))
            return null;

        // IsDefined filters out numeric strings like "2" that Enum.TryParse would accept
        if (Enum.TryParse<DayOfWeek>(day, ignoreCase: true, out var dow) && Enum.IsDefined(dow))
            return dow;

        throw new FormatException($"[{name}] не удалось разобрать день недели '{day}'");
    }

    private static DateOnly? ParseDate(string name, string? day)
    {
        if (string.IsNullOrEmpty(day))
            return null;

        if (DateOnly.TryParseExact(day, OnceDateFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date))
            return date;

        throw new FormatException($"[{name}] не удалось разобрать дату '{day}'");
    }
}