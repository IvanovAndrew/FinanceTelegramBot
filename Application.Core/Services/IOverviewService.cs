using Domain;

namespace Application.Core.Services;

public interface IOverviewService
{
    Task<Overview> Calculate(YearMonth monthFrom,
        DateTime now,
        Currency currency,
        CancellationToken cancellationToken);
}

public class OverviewService(
    IFinancialPeriodDataService financialPeriodDataService,
    IFinancialPeriodStrategy financialPeriodStrategy,
    IBalanceStatisticService balanceService,
    IDailyBudgetService dailyBudgetService,
    IObligationsService obligationsService,
    IForecastService forecastService)
    : IOverviewService
{
    public async Task<Overview> Calculate(
        YearMonth monthFrom,
        DateTime now,
        Currency currency,
        CancellationToken cancellationToken)
    {
        var data = await financialPeriodDataService.Load(
            monthFrom,
            currency,
            cancellationToken);

        var today = data.Today;

        var financialPeriod = financialPeriodStrategy.GetPeriod(data.Incomes, now);

        var balance = balanceService.Calculate(data, currency);

        var obligations = obligationsService.Calculate(data, today);

        var budget = dailyBudgetService.Calculate(
            data,
            financialPeriod,
            obligations);

        var forecast = forecastService.Calculate(data, financialPeriod);

        return new Overview(
            financialPeriod,
            balance.Income,
            balance.Expenses,
            balance.Savings,
            balance.Saldo,
            obligations,
            budget,
            forecast);
    }
}