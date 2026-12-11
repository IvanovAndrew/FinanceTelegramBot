using Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Api;

public record GetDayTransactionsRequestCommand : IRequest<IReadOnlyList<IMoneyTransfer>>
{
    public DateOnly Date { get; init; }
    public string Currency { get; init; }
}

public class GetDayTransactionsRequestCommandHandler(IFinanceRepository financeRepository, ILogger<GetDayTransactionsRequestCommandHandler> logger)
    : IRequestHandler<GetDayTransactionsRequestCommand, IReadOnlyList<IMoneyTransfer>>
{
    public async Task<IReadOnlyList<IMoneyTransfer>> Handle(GetDayTransactionsRequestCommand request,
        CancellationToken cancellationToken)
    {
        var currency = Currency.Parse(request.Currency);

        var query = new FinanceFilter
        {
            DateFrom = request.Date,
            DateTo = request.Date,
            Currency = currency
        };
        
        var incomes = await financeRepository.ReadIncomes(query, cancellationToken);
        var outcomes = await financeRepository.ReadOutcomes(query, cancellationToken);
        
        return incomes.Concat((IEnumerable<IMoneyTransfer>)outcomes).ToList();
    }
}