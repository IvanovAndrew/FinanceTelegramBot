using ExpenseSync.Abstractions;
using ExpenseSync.Domain;
using Microsoft.Extensions.Logging;

namespace ExpenseSync.Infrastructure;

// The synchronizer knows neither Google Sheets nor Supabase —
// only IMoneyTransferRepository. Sources/Destination differ
// solely by which implementations are injected via DI.
//
// Sources is a list, not a single repository: Income and Outcome physically
// reside in different Google Sheet lists (different row structures), so
// on the Sheets side there are two separate IMoneyTransferRepository instances.
// Previously there was only one source (only "sheet" = outcome) — because of this,
// incomes never reached Supabase, even though SaveIncome called SyncRange.
//
// Diff-based sync: read current data from destination, compare with
// source — delete only removed rows, insert only new ones.
// This reduces the number of DELETE/INSERT operations when most rows
// have not changed.
public class ExpenseSyncService(
    IReadOnlyList<IMoneyTransferRepository> sources,
    IMoneyTransferRepository destination,
    ILogger<ExpenseSyncService> logger)
{
    public async Task SyncRange(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        logger.LogInformation("Syncing expenses from {From} to {To}", from, to);

        var searchOptions = new MoneyTransferSearchOption { DateFrom = from, DateTo = to };

        // 1. Read all current data from sources (Google Sheets)
        var sourceExpenses = new List<MoneyTransfer>();
        foreach (var source in sources)
        {
            var fromSource = await source.Read(searchOptions, cancellationToken);
            logger.LogInformation("{Count} records read from {Source}", fromSource.Count, source.GetType().Name);
            sourceExpenses.AddRange(fromSource);
        }

        // 2. Read all current data from destination (Supabase)
        var destinationExpenses = await destination.Read(searchOptions, cancellationToken);
        logger.LogInformation("{Count} records read from destination", destinationExpenses.Count);

        // 3. Compute diff using set operations
        var comparer = MoneyTransferEqualityComparer.Instance;

        var sourceSet = new HashSet<MoneyTransfer>(sourceExpenses, comparer);
        var destinationSet = new HashSet<MoneyTransfer>(destinationExpenses, comparer);

        // Rows to delete: present in destination but removed from source
        var toDelete = destinationExpenses.Where(e => !sourceSet.Contains(e)).ToList();

        foreach (var transfer in toDelete)
        {
            logger.LogInformation("Deleting transfer: {Transfer}", Show(transfer));
        }

        // Rows to insert: present in source but not in destination
        var toInsert = sourceExpenses.Where(e => !destinationSet.Contains(e)).ToList();
        
        foreach (var transfer in toInsert)
        {
            logger.LogInformation("Inserting transfer: {Transfer}", Show(transfer));
        }

        logger.LogInformation("Diff result: {ToInsert} to insert, {ToDelete} to delete", toInsert.Count, toDelete.Count);

        // 4. Delete only removed rows
        if (toDelete.Count > 0)
        {
            int deleted = await destination.Delete(toDelete, cancellationToken);
            if (deleted == toDelete.Count)
            {
                logger.LogInformation("{Count} records deleted from destination", deleted);
            }
            else
            {
                logger.LogWarning("{Count} records deleted from destination (expected {ExpectedCount})", deleted, toDelete.Count);
            }
        }

        // 5. Insert only new rows
        if (toInsert.Count > 0)
        {
            await destination.Write(toInsert, cancellationToken);
            logger.LogInformation("{Count} records written to destination", toInsert.Count);
        }

        logger.LogInformation("Sync completed: {ToInsert} inserted, {ToDelete} deleted", toInsert.Count, toDelete.Count);
        
        static string Show(MoneyTransfer t) =>
            System.Text.Json.JsonSerializer.Serialize(t);
    }
}