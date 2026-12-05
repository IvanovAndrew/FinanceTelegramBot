using ExpenseSync;
using ExpenseSync.Abstractions;
using ExpenseSync.Domain;
using ExpenseSync.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace GoogleSpreadsheet;

// Previously named writeExpenseRepository/readExpenseRepository in the GoogleSheetAzureFunction constructor
// — renamed to sheet/supabase since that's literally what they are (see "sheet"/"supabase" keys
// in Program.cs registration); "write"/"read" were only correct in the context of one specific method.
public class ExpenseFunctions(
    [FromKeyedServices("sheet")] IMoneyTransferRepository sheetRepository,
    [FromKeyedServices("supabase")] IMoneyTransferRepository supabaseRepository,
    ExpenseSyncService expenseSyncService,
    ILogger<ExpenseFunctions> logger)
{
    [Function("GetAllExpenses")]
    public Task<IActionResult> GetAllExpenses(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get")] HttpRequest req,
        FunctionContext executionContext, CancellationToken cancellationToken)
    {
        var options = new MoneyTransferSearchOption
        {
            Mode = Mode.Outcome,
            DateFrom = DateOnly.TryParse(req.Query["dateFrom"], out var dateFrom) ? dateFrom : null,
            DateTo = DateOnly.TryParse(req.Query["dateTo"], out var dateTo) ? dateTo : null,
            Category = req.Query["category"].ToString(),
            SubCategory = req.Query["subCategory"].ToString(),
            Currency = string.IsNullOrEmpty(req.Query["currency"]) ? null : req.Query["currency"].ToString()
        };

        logger.LogInformation(
            "GetAllExpenses options: DateFrom={DateFrom} DateTo={DateTo} Category={Category} SubCategory={SubCategory} Currency={Currency}",
            options.DateFrom, options.DateTo, options.Category, options.SubCategory, options.Currency);

        return FunctionHttpHelpers.ExecuteGetAsync(
            async () =>
            {
                var expenses = await supabaseRepository.Read(options, cancellationToken);
                logger.LogInformation("All {Count} expenses are successfully read", expenses.Count);
                return expenses.Select(Mapper.ToDto);
            },
            logger,
            "read expenses");
    }

    [Function("SaveExpense")]
    public Task<HttpResponseData> SaveExpense(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequestData req,
        FunctionContext executionContext, CancellationToken cancellationToken)
    {
        return FunctionHttpHelpers.ExecutePostAsync(
            async () =>
            {
                var request = await req.ReadAsStringAsync();
                logger.LogInformation("SaveExpense received: {Request}", request);

                MoneyTransfer expense = JsonConvert.DeserializeObject<MoneyTransfer>(request);
                await sheetRepository.Write(new List<MoneyTransfer> { expense }, cancellationToken);

                // Previously this was "fire and forget" without await — in Azure Functions
                // it risks not completing before the execution context stops.
                // A single-day range is cheap, so we wait for sync to guarantee
                // that Supabase is actually updated, not just "maybe".
                await expenseSyncService.SyncRange(expense.Date, expense.Date, cancellationToken);

                logger.LogInformation("Expense is successfully saved");
            },
            req, logger, "save an expense");
    }

    [Function("SaveAllExpenses")]
    public Task<HttpResponseData> SaveAllExpenses(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequestData req,
        FunctionContext executionContext, CancellationToken cancellationToken)
    {
        return FunctionHttpHelpers.ExecutePostAsync(
            async () =>
            {
                var request = await req.ReadAsStringAsync();
                logger.LogInformation("SaveAllExpenses received: {Request}", request);

                List<MoneyTransfer> expenses = JsonConvert.DeserializeObject<List<MoneyTransfer>>(request) ?? [];
                logger.LogInformation("Deserialized {Count} expenses", expenses.Count);

                await sheetRepository.Write(expenses, cancellationToken);

                if (expenses.Count > 0)
                    await expenseSyncService.SyncRange(expenses.Min(m => m.Date), expenses.Max(m => m.Date), cancellationToken);

                logger.LogInformation("All expenses are successfully saved");
            },
            req, logger, "save expenses");
    }
}