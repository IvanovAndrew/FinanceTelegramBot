using ExpenseSync.Domain;

namespace ExpenseSync.Abstractions;

public interface IMoneyTransferRepository
{
    Task<IReadOnlyList<MoneyTransfer>> Read(MoneyTransferSearchOption searchOptions, CancellationToken cancellationToken);
    Task Write(IReadOnlyList<MoneyTransfer> moneyTransfers, CancellationToken cancellationToken);
    Task Delete(DateOnly from, DateOnly to, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes only the specific transfers that match the given business keys.
    /// Used for diff-based sync to avoid deleting unchanged rows.
    /// </summary>
    Task Delete(IReadOnlyList<MoneyTransfer> transfers, CancellationToken cancellationToken);
}