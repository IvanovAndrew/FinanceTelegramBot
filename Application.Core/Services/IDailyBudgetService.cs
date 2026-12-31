using Domain;
using Domain.Services;

namespace Application.Core.Services;

public interface IDailyBudgetService
{
    DailyBudget Calculate(FinancialPeriodData data, FinancialPeriod financialPeriod, ObligationsSummary obligations);

    /// <summary>Income and spending are counted over <paramref name="accountingRange"/> (a salary period) instead of the calendar month.</summary>
    DailyBudget Calculate(FinancialPeriodData data, FinancialPeriod financialPeriod, ObligationsSummary obligations, DateRange accountingRange);
}

public class DailyBudgetService(FinanceStatisticsService financeStatistics) : IDailyBudgetService
{
    public DailyBudget Calculate(FinancialPeriodData data, FinancialPeriod financialPeriod, ObligationsSummary obligations)
        => Calculate(data, financialPeriod, obligations, data.MonthRange.From.ToDateOnly(), data.MonthRange);

    public DailyBudget Calculate(FinancialPeriodData data, FinancialPeriod financialPeriod, ObligationsSummary obligations, DateRange accountingRange)
        => Calculate(data, financialPeriod, obligations, accountingRange.From, accountingRange);

    private DailyBudget Calculate(FinancialPeriodData data, FinancialPeriod financialPeriod, ObligationsSummary obligations, DateOnly from, IDateRange range)
    {
        var monthIncome = FinanceCalculator.Sum(
            data.Incomes,
            data.Currency,
            range);

        var dailyBudget = financeStatistics.CalculateMoneyPerDay(
            monthIncome,
            data.Outcomes,
            data.Savings,
            from,
            financialPeriod,
            obligations.Remaining);

        return dailyBudget;
    }
}