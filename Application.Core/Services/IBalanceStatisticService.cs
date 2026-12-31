using Domain;
using Domain.Services;

namespace Application.Core.Services;

public interface IBalanceStatisticService
{
    Balance Calculate(FinancialPeriodData data, Currency currency);

    Balance Calculate(FinancialPeriodData data, Currency currency, IDateRange range);
}

public class BalanceStatisticService : IBalanceStatisticService
{
    public Balance Calculate(
        FinancialPeriodData data,
        Currency currency)
        => Calculate(data, currency, data.MonthRange);

    public Balance Calculate(
        FinancialPeriodData data,
        Currency currency,
        IDateRange range)
    {
        var income = FinanceCalculator.Sum(
            data.Incomes,
            currency,
            range);

        var outcome = FinanceCalculator.Sum(
            data.Outcomes,
            currency,
            range);
        
        var savings = FinanceCalculator.Sum(
            data.Savings,
            currency,
            range);

        return new Balance(income, outcome, savings);
    }
}