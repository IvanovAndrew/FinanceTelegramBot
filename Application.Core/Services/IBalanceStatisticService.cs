using Domain;
using Domain.Services;

namespace Application.Core.Services;

public interface IBalanceStatisticService
{
    Balance Calculate(FinancialPeriodData data, Currency currency);
}

public class BalanceStatisticService : IBalanceStatisticService
{
    public Balance Calculate(
        FinancialPeriodData data,
        Currency currency)
    {
        var income = FinanceCalculator.Sum(
            data.Incomes,
            currency,
            data.MonthRange);

        var outcome = FinanceCalculator.Sum(
            data.Outcomes,
            currency,
            data.MonthRange);
        
        var savings = FinanceCalculator.Sum(
            data.Savings,
            currency,
            data.MonthRange);

        return new Balance(income, outcome, savings);
    }
}