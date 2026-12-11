using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Domain;
using Domain.Services;

namespace Application.Core.Services;

public interface IFinancialPeriodDataService
{
    Task<FinancialPeriodData> Load(
        YearMonth dateFrom,
        Currency currency,
        CancellationToken cancellationToken);
}

public record FinancialPeriodData(
    Currency Currency,
    DateOnly Today,
    MonthRange MonthRange,
    IReadOnlyList<Income> Incomes,
    IReadOnlyList<Outcome> Outcomes,
    IReadOnlyList<Outcome> Savings,
    IReadOnlyCollection<RecurringExpenseDefinition> RecurringDefinitions,
    IReadOnlyList<Outcome> RecurringHistory);

public class FinancialPeriodDataService(
    IFinanceRepository financeRepository,
    IRecurringExpenseDefinitionsRepository recurringExpenseDefinitionsRepository,
    IDateTimeService dateTimeService)
    : IFinancialPeriodDataService
{
    public async Task<FinancialPeriodData> Load(
        YearMonth dateFrom,
        Currency currency,
        CancellationToken cancellationToken)
    {
        var today = dateTimeService.Today();

        var period = SpendingHistoryPeriod.FromCalculationStart(today, dateFrom);

        var recurringDefinitions =
            await recurringExpenseDefinitionsRepository.GetActiveDefinitions(
                currency,
                cancellationToken);

        var (outcomes, incomes, currencyExchanges) =
            await LoadIncomesAndOutcomes(period, currency, cancellationToken);

        var recurringHistory = await LoadExtraRecurringHistoryIfNeeded(
            outcomes,
            recurringDefinitions,
            period,
            today,
            currency,
            cancellationToken);

        var allIncomes = incomes
            .Concat(currencyExchanges
                .Where(x => x.TargetAmount.Currency == currency)
                .Select(x => new Income
                {
                    Date = x.Date,
                    Amount = x.TargetAmount
                }))
            .ToList();

        var allOutcomes = outcomes
            .Where(c => c.Category?.Code != Categories.Outcome.Savings.Code)
            .Concat(currencyExchanges
                .Where(x => x.SourceAmount.Currency == currency)
                .Select(x => new Outcome
                {
                    Date = x.Date,
                    Amount = x.SourceAmount
                }))
            .ToList();
        
        var allSavings = outcomes
            .Where(c => c.Category?.Code == Categories.Outcome.Savings.Code)
            .ToList();

        if (!allIncomes.Any() && !allOutcomes.Any() && !allSavings.Any())
            throw new NoFinanceDataException();

        var monthRange = new MonthRange
        {
            From = dateFrom,
            To = YearMonth.From(today)
        };

        

        return new FinancialPeriodData(
            currency,
            today,
            monthRange,
            allIncomes,
            allOutcomes,
            allSavings,
            recurringDefinitions,
            recurringHistory);
    }

    private async Task<IReadOnlyList<Outcome>> LoadExtraRecurringHistoryIfNeeded(
        IReadOnlyList<Outcome> alreadyLoaded,
        IReadOnlyCollection<RecurringExpenseDefinition> recurringDefinitions,
        SpendingHistoryPeriod period,
        DateOnly today,
        Currency currency,
        CancellationToken cancellationToken)
    {
        var earliestRequired =
            RecurringExpenseHistoryRequirement.EarliestRequiredDate(
                recurringDefinitions,
                today);

        if (earliestRequired >= period.From)
            return alreadyLoaded;

        var extra = await financeRepository.ReadOutcomes(
            new FinanceFilter
            {
                Currency = currency,
                DateFrom = earliestRequired,
                DateTo = period.From.AddDays(-1)
            },
            cancellationToken);

        return extra.Concat(alreadyLoaded).ToList();
    }

    private async Task<(
        IReadOnlyList<Outcome> Outcomes,
        IReadOnlyList<Income> Incomes,
        IReadOnlyList<CurrencyExchange> CurrencyExchanges)> LoadIncomesAndOutcomes(
        SpendingHistoryPeriod period,
        Currency currency,
        CancellationToken cancellationToken)
    {
        var filter = new FinanceFilter
        {
            Currency = currency,
            DateFrom = period.From
        };

        var outcomesTask = financeRepository.ReadOutcomes(
            filter,
            cancellationToken);

        var incomesTask = financeRepository.ReadIncomes(
            filter with { Currency = null },
            cancellationToken);

        var currencyExchangeTask = financeRepository.ReadCurrencyExchanges(
            currency,
            period.From,
            period.To,
            cancellationToken);

        await Task.WhenAll(
            outcomesTask,
            incomesTask,
            currencyExchangeTask);

        return (
            await outcomesTask,
            await incomesTask,
            await currencyExchangeTask);
    }
}