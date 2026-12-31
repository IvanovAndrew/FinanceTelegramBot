using Domain;
using Domain.Services;

namespace Application.Core.Services;

public interface IOverviewService
{
    /// <summary>
    /// Overview of the salary period that contains <paramref name="periodDate"/> (the current one when null).
    /// Only the current period has a budget, obligations and a forecast.
    /// </summary>
    Task<Overview> Calculate(DateOnly? periodDate,
        DateTime now,
        Currency currency,
        CancellationToken cancellationToken);
}

public class PeriodNotFoundException(DateOnly date) : Exception($"No accounting period contains {date}.");

public class OverviewService(
    IFinancialPeriodDataService financialPeriodDataService,
    IAccountingPeriodCalendar periodCalendar,
    ISpendingDayPolicy spendingDayPolicy,
    IBalanceStatisticService balanceService,
    IDailyBudgetService dailyBudgetService,
    IObligationsService obligationsService,
    IForecastService forecastService)
    : IOverviewService
{
    public async Task<Overview> Calculate(
        DateOnly? periodDate,
        DateTime now,
        Currency currency,
        CancellationToken cancellationToken)
    {
        // Far enough back to see the payments around the period, and the previous period for navigation
        var reference = periodDate ?? DateOnly.FromDateTime(now);
        var from = reference.AddMonths(-3);

        var data = await financialPeriodDataService.Load(
            YearMonth.From(from),
            currency,
            cancellationToken);

        var today = data.Today;
        var periods = periodCalendar.Build(data.Incomes, currency, today, from);

        var period = periodDate is null
            ? periods[^1]
            : periods.FirstOrDefault(p => p.Includes(periodDate.Value)) ?? throw new PeriodNotFoundException(periodDate.Value);

        var range = new DateRange(period.Start, period.IsCurrent ? today : period.End);
        var balance = balanceService.Calculate(data, currency, range);

        if (!period.IsCurrent)
        {
            var zero = Money.Zero(currency);
            return new Overview(
                new FinancialPeriod(period.Start, period.End, includeStart: false),
                balance.Income,
                balance.Expenses,
                balance.Savings,
                balance.Saldo,
                new ObligationsSummary(zero, []),
                new DailyBudget(zero, zero),
                new FinancialForecast(period.End, balance.Expenses, balance.Saldo),
                period);
        }

        // Budget counts the days left until the next payday; the forecast looks at the whole period
        var financialPeriod = new FinancialPeriod(today, period.NextPaymentDay, spendingDayPolicy.CanInclude(now));
        var obligations = obligationsService.Calculate(data, today);
        var budget = dailyBudgetService.Calculate(data, financialPeriod, obligations, range);
        var forecast = forecastService.Calculate(data, new FinancialPeriod(period.Start, period.End), range);

        return new Overview(
            financialPeriod,
            balance.Income,
            balance.Expenses,
            balance.Savings,
            balance.Saldo,
            obligations,
            budget,
            forecast,
            period);
    }
}
