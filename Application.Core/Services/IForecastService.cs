using System;
using Domain;
using Domain.Services;

namespace Application.Core.Services;

public interface IForecastService
{
    FinancialForecast Calculate(
        FinancialPeriodData data,
        FinancialPeriod financialPeriod);
}

public class ForecastService(
    Domain.FinancialForecastCalculator calculator)
    : IForecastService
{
    public FinancialForecast Calculate(
        FinancialPeriodData data,
        FinancialPeriod financialPeriod)
    {
        var income = FinanceCalculator.Sum(
            data.Incomes,
            data.Currency,
            data.MonthRange);

        return calculator.Calculate(
            income,
            data.Outcomes,
            financialPeriod,
            data.Today);
    }
}