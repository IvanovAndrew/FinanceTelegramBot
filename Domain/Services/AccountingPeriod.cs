namespace Domain.Services;

/// <summary>
/// A stretch of money life between two paydays, e.g. 30 Dec - 31 Jan.
/// <see cref="End"/> is inclusive; for the current period it is an estimate: the day before the next payday.
/// </summary>
/// <param name="PaymentOverdue">The next payment was expected already but has not arrived; the end is moved to the following one.</param>
public sealed record AccountingPeriod(DateOnly Start, DateOnly End, bool IsCurrent, bool PaymentOverdue = false)
{
    public DateOnly NextPaymentDay => End.AddDays(1);

    public bool Includes(DateOnly date) => Start <= date && date <= End;
}

public enum HolidayShift
{
    None,
    Next,
    Previous,
}

/// <summary>Which incomes open a new period: their category, the usual day of the month and what to do when that day is a day off.</summary>
public sealed record PeriodAnchor(IReadOnlyCollection<string> CategoryCodes, int PaymentDay, HolidayShift Shift = HolidayShift.None);

public interface IPeriodAnchorProvider
{
    /// <summary>null: the currency has no regular payment, so periods are calendar months.</summary>
    PeriodAnchor? GetAnchor(Currency currency);
}

public interface IWorkingDayCalendar
{
    bool IsWorkingDay(DateOnly day);
}
