using Domain;
using MediatR;

namespace Application.Api;

public record GetTransactionsApiCommand : IRequest<IReadOnlyDictionary<DateOnly, DayTransactions>>
{
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public Currency Currency { get; init; }
}