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
    {
        var zero = Money.Zero(income.Currency);

        var spentSoFar = SumOutcomes(outcomes, monthFrom, zero);
        var savedSoFar = SumOutcomes(savings, monthFrom, zero);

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

    private static Money SumOutcomes(IEnumerable<Outcome> outcomes, YearMonth monthFrom, Money zero)
    {
        return outcomes
            .Where(o => monthFrom.ToDateOnly() <= o.Date)
            .Select(o => o.Amount)
            .Aggregate(zero, (a, b) => a + b);
    }
}