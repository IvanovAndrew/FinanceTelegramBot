using Domain;
using Domain.Services;

namespace Application.Core.Services;

public interface IDailyBudgetService
{
    DailyBudget Calculate(FinancialPeriodData data, FinancialPeriod financialPeriod, ObligationsSummary obligations);
}

public class DailyBudgetService(FinanceStatisticsService financeStatistics) : IDailyBudgetService
{
    public DailyBudget Calculate(FinancialPeriodData data, FinancialPeriod financialPeriod, ObligationsSummary obligations)
    {
        var monthIncome = FinanceCalculator.Sum(
            data.Incomes,
            data.Currency,
            data.MonthRange);

        var dailyBudget = financeStatistics.CalculateMoneyPerDay(
            monthIncome,
            data.Outcomes,
            data.Savings,
            data.MonthRange.From,
            financialPeriod,
            obligations.Remaining);

        return dailyBudget;
    }
}