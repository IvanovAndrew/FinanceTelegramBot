namespace Domain.Services;

public static class RecurringExpenseHistoryRequirement
{
    public static DateOnly EarliestRequiredDate(
        IReadOnlyCollection<RecurringExpenseDefinition> definitions, DateOnly today)
    {
        var previousPeriodStarts = definitions
            .Where(d => d.Amount is AmountRule.PriorPeriod && d.Schedule is not Schedule.Once)
            .Select(d => RecurringPeriodCalculator.PreviousPeriod(d.Schedule, today).From)
            .ToList();

        return previousPeriodStarts.Count == 0 ? today : previousPeriodStarts.Min();
    }
}