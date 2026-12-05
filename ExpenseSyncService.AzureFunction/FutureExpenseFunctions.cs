using ExpenseSync.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace GoogleSpreadsheet;

public class FutureExpenseFunctions(
    IFutureExpenseRepository futureExpenseRepository,
    ILogger<FutureExpenseFunctions> logger)
{
    [Function("GetFutureExpenses")]
    public Task<IActionResult> GetFutureExpenses(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get")] HttpRequest req,
        FunctionContext executionContext, CancellationToken cancellationToken)
    {
        var currency = string.IsNullOrEmpty(req.Query["currency"]) ? string.Empty : req.Query["currency"].ToString();
        logger.LogInformation("Collecting future expenses for currency: {Currency}", currency);

        return FunctionHttpHelpers.ExecuteGetAsync(
            async () =>
            {
                var futureExpenses = await futureExpenseRepository.Read(currency, cancellationToken);
                logger.LogInformation("All {Count} future expenses are successfully read", futureExpenses.Count);
                return futureExpenses.Select(Mapper.ToFutureExpenseDto);
            },
            logger,
            "read future expenses");
    }
}