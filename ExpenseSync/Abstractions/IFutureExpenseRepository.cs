using ExpenseSync.Domain;

namespace ExpenseSync.Abstractions;

public interface IFutureExpenseRepository
{
    Task<IReadOnlyList<FutureExpense>> Read(string currency, CancellationToken cancellationToken);
}