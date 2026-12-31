namespace Domain.Services;

public interface IAccountingPeriodCalendar
{
    /// <summary>Periods that end on or after <paramref name="from"/>, oldest first. The last one is the current period.</summary>
    IReadOnlyList<AccountingPeriod> Build(IEnumerable<Income> incomes, Currency currency, DateOnly today, DateOnly from);
}

/// <summary>
/// Splits time into periods by the dates the salary (or another regular income) really arrived.
/// A payment belongs to the payday it is closest to, so a salary paid on 30 Dec for 1 Jan opens the period of January
/// and the next payment is expected on 1 Feb. A payment that is late is not expected in the past: the end is moved on.
/// </summary>
public sealed class AccountingPeriodCalendar(IPeriodAnchorProvider anchors, IWorkingDayCalendar workingDays)
    : IAccountingPeriodCalendar
{
    private static readonly PeriodAnchor CalendarMonth = new([], 1);

    public IReadOnlyList<AccountingPeriod> Build(IEnumerable<Income> incomes, Currency currency, DateOnly today, DateOnly from)
    {
        var anchor = anchors.GetAnchor(currency);
        var starts = anchor is null ? [] : PaymentStarts(incomes, currency, anchor, today);

        if (starts.Count == 0)
        {
            anchor = CalendarMonth;
            starts = MonthStarts(from, today);
        }

        var periods = new List<AccountingPeriod>();

        for (var i = 0; i + 1 < starts.Count; i++)
            periods.Add(new AccountingPeriod(starts[i], starts[i + 1].AddDays(-1), IsCurrent: false));

        var last = starts[^1];
        var (next, overdue) = NextPayment(last, anchor!, today);
        periods.Add(new AccountingPeriod(last, next.AddDays(-1), IsCurrent: true, overdue));

        return periods.Where(p => p.End >= from).ToList();
    }

    private List<DateOnly> PaymentStarts(IEnumerable<Income> incomes, Currency currency, PeriodAnchor anchor, DateOnly today)
    {
        return incomes
            .Where(i => i.Category is not null
                        && anchor.CategoryCodes.Contains(i.Category.Code)
                        && i.Amount.Currency == currency
                        && i.Date <= today)
            .Select(i => i.Date)
            .Distinct()
            .GroupBy(d => NominalMonth(d, anchor))
            .Select(g => g.Min())
            .Order()
            .ToList();
    }

    private static List<DateOnly> MonthStarts(DateOnly from, DateOnly today)
    {
        var result = new List<DateOnly>();
        for (var m = YearMonth.From(from); m <= YearMonth.From(today); m = m.Next())
            result.Add(m.ToDateOnly());
        return result;
    }

    /// <summary>The payday a payment belongs to: the nearest one, even if the money came in the previous month.</summary>
    private YearMonth NominalMonth(DateOnly date, PeriodAnchor anchor)
    {
        var month = YearMonth.From(date);

        return new[] { month.Previous(), month, month.Next() }
            .OrderBy(m => Math.Abs(PaymentDay(m, anchor).DayNumber - date.DayNumber))
            .ThenBy(m => m)
            .First();
    }

    private (DateOnly Next, bool Overdue) NextPayment(DateOnly lastStart, PeriodAnchor anchor, DateOnly today)
    {
        var nominal = NominalMonth(lastStart, anchor).Next();
        var next = PaymentDay(nominal, anchor);
        var overdue = false;

        // Today counts as late too: until the income is entered the period must not end today.
        while (next <= today || next <= lastStart)
        {
            overdue |= next <= today;
            nominal = nominal.Next();
            next = PaymentDay(nominal, anchor);
        }

        return (next, overdue);
    }

    private DateOnly PaymentDay(YearMonth month, PeriodAnchor anchor)
    {
        var day = Math.Min(anchor.PaymentDay, DateTime.DaysInMonth(month.Year, month.Month));
        var date = new DateOnly(month.Year, month.Month, day);

        while (anchor.Shift != HolidayShift.None && !workingDays.IsWorkingDay(date))
            date = date.AddDays(anchor.Shift == HolidayShift.Next ? 1 : -1);

        return date;
    }
}
