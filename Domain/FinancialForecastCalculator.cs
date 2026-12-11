using Domain.Services;

namespace Domain;

public class FinancialForecastCalculator
{
    public FinancialForecast Calculate(
        Money income,
        IEnumerable<Outcome> outcomes,
        FinancialPeriod period,
        DateOnly today)
    {
        var zero = Money.Zero(income.Currency);

        var spent = outcomes
            .Where(o => period.Start <= o.Date && o.Date <= today)
            .Select(o => o.Amount)
            .Aggregate(zero, (sum, amount) => sum + amount);

        var elapsedDays = today.DayNumber - period.Start.DayNumber + 1;
        var totalDays = period.End.DayNumber - period.Start.DayNumber + 1;

        if (elapsedDays <= 0 || today > period.End)
            throw new ArgumentOutOfRangeException(nameof(today));

        var dailyRate = spent / elapsedDays;
        var forecastExpenses = dailyRate * totalDays;
        var forecastBalance = income - forecastExpenses;

        return new FinancialForecast(
            period.End,
            forecastExpenses,
            forecastBalance);
    }
}