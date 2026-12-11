using Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Api;

public class GetTransactionsApiHandler(IFinanceRepository financeRepository, ILogger<GetTransactionsApiHandler> logger) : IRequestHandler<GetTransactionsApiCommand, IReadOnlyDictionary<DateOnly, IReadOnlyList<Transaction>>>
{
    public async Task<IReadOnlyDictionary<DateOnly, IReadOnlyList<Transaction>>> Handle(GetTransactionsApiCommand request, CancellationToken cancellationToken)
    {
        var outcomes = await financeRepository.ReadOutcomes(new FinanceFilter(){DateFrom = request.StartDate, DateTo = request.EndDate, Currency = request.Currency}, cancellationToken);
        var incomes = await financeRepository.ReadIncomes(new FinanceFilter(){DateFrom = request.StartDate, DateTo = request.EndDate, Currency = request.Currency}, cancellationToken);

        var result = new Dictionary<DateOnly, IReadOnlyList<Transaction>>();
        
        for (var date = request.StartDate; date <= request.EndDate; date = date.AddDays(1))
        {
            var shopToOutcomes = new Dictionary<Shop, List<Outcome>>();
            var shopToIncomes = new Dictionary<Shop, List<Income>>();

            foreach (var outcome in outcomes)
            {
                if (outcome.Date != date) continue;

                var shop = outcome.Shop ?? Shop.Create(outcome.Category.Name);
                if (!shopToOutcomes.TryGetValue(shop, out var checkPositions))
                {
                    checkPositions = new List<Outcome>();
                    shopToOutcomes[shop] = checkPositions;
                }

                checkPositions.Add(outcome);
            }

            foreach (var income in incomes)
            {
                if (income.Date != date) continue;

                var shop = income.Shop ?? Shop.Create(income.Category.Name);
                if (!shopToIncomes.TryGetValue(shop, out var checkPositions))
                {
                    checkPositions = new List<Income>();
                    shopToIncomes[shop] = checkPositions;
                }

                checkPositions.Add(income);
            }

            if (shopToOutcomes.Any() || shopToIncomes.Any())
            {
                result[date] = shopToOutcomes
                    .Select(x => new Transaction { Shop = x.Key, Date = date, Positions = x.Value })
                    .Concat(shopToIncomes.Select(x => new Transaction { Shop = x.Key, Date = date, Positions = x.Value }))
                    .ToList();
            }
        }

        return result;
    }
}