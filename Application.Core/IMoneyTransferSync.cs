using Domain;

namespace Application.Core;

public interface IMoneyTransferSync
{
    Task<Result<bool>> Sync(YearMonth month, CancellationToken cancellationToken) => Sync(month.ToDateOnly(1), month.ToLastDayOfMonth(), cancellationToken);
    Task<Result<bool>> Sync(DateOnly from, CancellationToken cancellationToken) => Sync(from, from, cancellationToken);
    Task<Result<bool>> Sync(DateOnly from, DateOnly to, CancellationToken cancellationToken);
}