using Domain;

namespace Application.Bot;

public interface IExpenseSyncService
{
    Task<Result<bool>> SyncRange(DateOnly from, DateOnly to, CancellationToken cancellationToken);
}