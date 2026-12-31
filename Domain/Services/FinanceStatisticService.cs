namespace Domain.Services;

public class FinanceStatisticsService
{
    public DailyBudget CalculateMoneyPerDay(
        Money income,
        IEnumerable<Outcome> outcomes,
        IEnumerable<Outcome> savings,
        YearMonth monthFrom,
        FinancialPeriod period,
        Money obligationsRemaining)
        => CalculateMoneyPerDay(income, outcomes, savings, monthFrom.ToDateOnly(), period, obligationsRemaining);

    /// <summary>Spending is counted from an exact day, e.g. the start of a salary period.</summary>
    public DailyBudget CalculateMoneyPerDay(
        Money income,
        IEnumerable<Outcome> outcomes,
        IEnumerable<Outcome> savings,
        DateOnly from,
        FinancialPeriod period,
        Money obligationsRemaining)
    {
        var zero = Money.Zero(income.Currency);

        var spentSoFar = SumOutcomes(outcomes, from, zero);
        var savedSoFar = SumOutcomes(savings, from, zero);

        var moneyLeft = income
                        - spentSoFar
                        - savedSoFar
                        - obligationsRemaining;

        var dailyMoney = moneyLeft.Amount > 0
            ? moneyLeft / period.DaysRemaining
            : zero;

        var todayOutcome = outcomes
            .Where(o => o.Date == period.Start)
            .Select(o => o.Amount)
            .Aggregate(zero, (a, b) => a + b);

        return new DailyBudget(dailyMoney, todayOutcome);
    }

    private static Money SumOutcomes(IEnumerable<Outcome> outcomes, DateOnly from, Money zero)
    {
        return outcomes
            .Where(o => from <= o.Date)
            .Select(o => o.Amount)
            .Aggregate(zero, (a, b) => a + b);
    }
}