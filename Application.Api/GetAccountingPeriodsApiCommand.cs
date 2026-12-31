using Application.Core.Services;
using Domain;
using Domain.Services;
using MediatR;

namespace Application.Api;

public record GetAccountingPeriodsApiCommand : IRequest<IReadOnlyList<AccountingPeriod>>
{
    public Currency Currency { get; init; } = null!;
    public int Count { get; init; } = 12;
}

public class GetAccountingPeriodsApiCommandHandler(
    IFinanceRepository financeRepository,
    IAccountingPeriodCalendar calendar,
    IDateTimeService dateTimeService)
    : IRequestHandler<GetAccountingPeriodsApiCommand, IReadOnlyList<AccountingPeriod>>
{
    public async Task<IReadOnlyList<AccountingPeriod>> Handle(GetAccountingPeriodsApiCommand request, CancellationToken cancellationToken)
    {
        var count = Math.Clamp(request.Count, 1, 60);
        var today = dateTimeService.Today();
        var from = today.AddMonths(-(count + 1));

        // Incomes of every currency: only the anchor ones matter and the calendar filters them itself
        var incomes = await financeRepository.ReadIncomes(new FinanceFilter { DateFrom = from }, cancellationToken);

        return calendar.Build(incomes, request.Currency, today, from).TakeLast(count).ToList();
    }
}
