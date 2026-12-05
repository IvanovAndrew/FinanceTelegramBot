namespace Domain.Services;

public abstract record Schedule
{
    private Schedule() { }

    // Every month; day of month, last day, or unspecified
    public sealed record Monthly(MonthDay Day) : Schedule;

    // Every week; day of week may be unspecified
    public sealed record Weekly(DayOfWeek? Day) : Schedule;

    // Every two weeks; Anchor is needed to know which week is "the right one"
    public sealed record Biweekly(DayOfWeek? Day, DateOnly? Anchor) : Schedule;

    // One-time payment; date may not be known yet
    public sealed record Once(DateOnly? Date) : Schedule;
}

public abstract record MonthDay
{
    private MonthDay() { }

    public sealed record Fixed(int Number) : MonthDay   // validate 1..31 in constructor/factory
    {
        public int Number { get; } = Number is >= 1 and <= 31
            ? Number
            : throw new ArgumentOutOfRangeException(nameof(Number));
    }
    public sealed record Last : MonthDay;
    public sealed record Unspecified : MonthDay;
}

public abstract record AmountRule
{
    private AmountRule() { }

    public sealed record Fixed(Money Amount) : AmountRule;
    public sealed record PriorPeriod(Currency Currency) : AmountRule;
}

public record RecurringExpenseDefinition(
    string Name,
    Category Category,
    SubCategory? SubCategory,
    Shop? Shop,
    Schedule Schedule,
    AmountRule Amount
);