namespace Domain.Services;

public readonly record struct PaymentDateRange(DateOnly Start, DateOnly End)
{
    public bool IsSingleDay => Start == End;

    public static PaymentDateRange On(DateOnly date) => new(date, date);
}

public record MissingRecurringExpense(
    RecurringExpenseDefinition Definition,
    Money? ResolvedAmount,
    PaymentDateRange PaymentDate);

public interface IRecurringExpensesService
{
    IReadOnlyList<MissingRecurringExpense> GetMissingRecurringExpenses(
        IReadOnlyCollection<RecurringExpenseDefinition> definitions,
        IEnumerable<Outcome> allExpenses,
        DateOnly today);
}

public class RecurringExpensesService : IRecurringExpensesService
{
    public IReadOnlyList<MissingRecurringExpense> GetMissingRecurringExpenses(
        IReadOnlyCollection<RecurringExpenseDefinition> definitions,
        IEnumerable<Outcome> allExpenses,
        DateOnly today)
    {
        var history = allExpenses as IReadOnlyCollection<Outcome> ?? allExpenses.ToList();
        var missing = new List<MissingRecurringExpense>();

        foreach (var def in definitions)
        {
            foreach (var period in RecurringPeriodCalculator.PeriodsUntilEndOfMonth(def.Schedule, today))
            {
                var alreadyPaid = history.Any(e => Matches(def, e) && period.Contains(e.Date));
                if (alreadyPaid) continue;

                missing.Add(new MissingRecurringExpense(
                    def,
                    Resolve(def, history, today),
                    RecurringPeriodCalculator.ExpectedPaymentDates(def.Schedule, period)));
            }
        }

        return missing;
    }

    // Single criterion "this expense belongs to this definition" for payment check and prior period search
    private static bool Matches(RecurringExpenseDefinition def, Outcome e) =>
        e.Category == def.Category && e.SubCategory == def.SubCategory && e.Shop == def.Shop &&
        def.Amount switch
        {
            AmountRule.Fixed f => e.Amount == f.Amount,
            AmountRule.PriorPeriod p => e.Amount.Currency == p.Currency,
            _ => throw new ArgumentOutOfRangeException(nameof(def.Amount))
        };

    private static Money? Resolve(RecurringExpenseDefinition def, IReadOnlyCollection<Outcome> history, DateOnly today) =>
        def.Amount switch
        {
            AmountRule.Fixed f => f.Amount,
            AmountRule.PriorPeriod p => ResolveFromPriorPeriod(def, p.Currency, history, today),
            _ => throw new ArgumentOutOfRangeException(nameof(def.Amount))
        };

    private static Money? ResolveFromPriorPeriod(
        RecurringExpenseDefinition def, Currency currency, IReadOnlyCollection<Outcome> history, DateOnly today)
    {
        // A one-time payment has no prior period
        if (def.Schedule is Schedule.Once) return null;

        var previousPeriod = RecurringPeriodCalculator.PreviousPeriod(def.Schedule, today);

        var match = history
            .Where(e => Matches(def, e) && previousPeriod.Contains(e.Date))
            .ToList();

        if (match.Count == 0) return null;

        return match.Aggregate(Money.Zero(currency), (sum, e) => sum + e.Amount);
    }
}