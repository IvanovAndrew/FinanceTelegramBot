namespace Domain.Services;

public readonly record struct PeriodRange(DateOnly From, DateOnly To)
{
    public bool Contains(DateOnly date) => date >= From && date <= To;
}

public static class RecurringPeriodCalculator
{
    public static PaymentDateRange ExpectedPaymentDates(Schedule schedule, PeriodRange period) => schedule switch
    {
        Schedule.Monthly { Day: MonthDay.Fixed f } => PaymentDateRange.On(
            new DateOnly(period.From.Year, period.From.Month,
                Math.Min(f.Number, DateTime.DaysInMonth(period.From.Year, period.From.Month)))),

        Schedule.Monthly { Day: MonthDay.Last } => PaymentDateRange.On(period.To),

        Schedule.Weekly { Day: not null } => PaymentDateRange.On(period.From),
        Schedule.Biweekly { Anchor: not null } => PaymentDateRange.On(period.From),

        Schedule.Once { Date: { } date } => PaymentDateRange.On(date),

        _ => new PaymentDateRange(period.From, period.To)
    };
    
    public static IEnumerable<PeriodRange> PeriodsUntilEndOfMonth(Schedule schedule, DateOnly today)
    {
        var monthEnd = new DateOnly(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month));

        switch (schedule)
        {
            case Schedule.Monthly:
                yield return CurrentPeriod(schedule, today);
                yield break;

            case Schedule.Once { Date: { } date }:
                if (date.Year == today.Year && date.Month == today.Month)
                    yield return new PeriodRange(date, date);
                yield break;

            case Schedule.Once:
                yield return new PeriodRange(new DateOnly(today.Year, today.Month, 1), monthEnd);
                yield break;
        }

        var step = StepDays(schedule);
        var period = CurrentPeriod(schedule, today);

        while (period.From <= monthEnd)
        {
            yield return period;
            period = Shift(period, step);
        }
    }

    public static PeriodRange CurrentPeriod(Schedule schedule, DateOnly today) => schedule switch
    {
        Schedule.Monthly => MonthRange(YearMonth.From(today)),

        Schedule.Weekly { Day: { } day } =>
            Aligned(today, length: 7, offset: Mod((int)today.DayOfWeek - (int)day, 7)),
        Schedule.Weekly => Rolling(today, length: 7),

        Schedule.Biweekly { Anchor: { } anchor } =>
            Aligned(today, length: 14, offset: Mod(today.DayNumber - anchor.DayNumber, 14)),
        Schedule.Biweekly => Rolling(today, length: 14),

        _ => throw new NotSupportedException($"For {schedule.GetType().Name} there is no concept of period")
    };

    public static PeriodRange PreviousPeriod(Schedule schedule, DateOnly today) => schedule switch
    {
        Schedule.Monthly => MonthRange(YearMonth.From(today).Previous()),
        Schedule.Weekly or Schedule.Biweekly => Shift(CurrentPeriod(schedule, today), -StepDays(schedule)),
        _ => throw new NotSupportedException($"For {schedule.GetType().Name} there is no concept of period")
    };

    private static int StepDays(Schedule schedule) => schedule switch
    {
        Schedule.Weekly => 7,
        Schedule.Biweekly => 14,
        _ => throw new NotSupportedException()
    };

    // Window ends today: old behavior when the day is unknown
    private static PeriodRange Rolling(DateOnly today, int length) =>
        new(today.AddDays(1 - length), today);

    // Window starts on the payment day and contains today; offset = how many days have passed since the start of the window
    private static PeriodRange Aligned(DateOnly today, int length, int offset)
    {
        var from = today.AddDays(-offset);
        return new PeriodRange(from, from.AddDays(length - 1));
    }

    private static PeriodRange Shift(PeriodRange p, int days) =>
        new(p.From.AddDays(days), p.To.AddDays(days));

    private static int Mod(int a, int n) => ((a % n) + n) % n; // correct for negative numbers

    private static PeriodRange MonthRange(YearMonth month)
    {
        var lastDay = DateTime.DaysInMonth(month.Year, month.Month);
        return new PeriodRange(new DateOnly(month.Year, month.Month, 1), new DateOnly(month.Year, month.Month, lastDay));
    }
}