using System;
using Domain;
using Domain.Services;

namespace Application.Core.Services;

public interface IForecastService
{
    FinancialForecast Calculate(
        FinancialPeriodData data,
        FinancialPeriod financialPeriod);

    /// <summary>Income is taken over <paramref name="incomeRange"/> (a salary period) instead of the calendar month.</summary>
    FinancialForecast Calculate(
        FinancialPeriodData data,
        FinancialPeriod financialPeriod,
        IDateRange incomeRange);
}

public class ForecastService(
    Domain.FinancialForecastCalculator calculator)
    : IForecastService
{
    public FinancialForecast Calculate(
        FinancialPeriodData data,
        FinancialPeriod financialPeriod)
        => Calculate(data, financialPeriod, data.MonthRange);

    public FinancialForecast Calculate(
        FinancialPeriodData data,
        FinancialPeriod financialPeriod,
        IDateRange incomeRange)
    {
        var income = FinanceCalculator.Sum(
            data.Incomes,
            data.Currency,
            incomeRange);

        return calculator.Calculate(
            income,
            data.Outcomes,
            financialPeriod,
            data.Today);
    }
}