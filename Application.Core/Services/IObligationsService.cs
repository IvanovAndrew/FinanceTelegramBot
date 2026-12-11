using System;
using System.Threading;
using System.Threading.Tasks;
using Domain;
using Domain.Services;

namespace Application.Core.Services;

public interface IObligationsService
{
    ObligationsSummary Calculate(FinancialPeriodData data, DateOnly today);
}

public class ObligationsService(
    IRecurringExpensesService recurringExpensesService)
    : IObligationsService
{
    public ObligationsSummary Calculate(
        FinancialPeriodData data,
        DateOnly today)
    {
        var missing = recurringExpensesService.GetMissingRecurringExpenses(
            data.RecurringDefinitions,
            data.RecurringHistory,
            today);

        var remaining = missing
            .Select(x => x.ResolvedAmount ?? Money.Zero(data.Currency))
            .Aggregate(
                Money.Zero(data.Currency),
                (sum, amount) => sum + amount);

        return new ObligationsSummary(remaining, missing);
    }
}