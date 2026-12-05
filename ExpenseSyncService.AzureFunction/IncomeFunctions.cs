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

public class IncomeFunctions(
    [FromKeyedServices("sheet-income")] IMoneyTransferRepository sheetIncomeRepository,
    [FromKeyedServices("supabase")] IMoneyTransferRepository supabaseRepository,
    ExpenseSyncService expenseSyncService,
    ILogger<IncomeFunctions> logger)
{
    [Function("SaveIncome")]
    public async Task<HttpResponseData> SaveIncome(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequestData req,
        FunctionContext executionContext, CancellationToken cancellationToken)
    {
        var request = await req.ReadAsStringAsync();
        logger.LogInformation("SaveIncome received: {Request}", request);

        MoneyTransfer income = JsonConvert.DeserializeObject<MoneyTransfer>(request);
        if (income == null)
        {
            logger.LogError("Income is missing");
            return await FunctionHttpHelpers.BadRequestResponse(req, "Missing income");
        }

        return await FunctionHttpHelpers.ExecutePostAsync(
            async () =>
            {
                await sheetIncomeRepository.Write(new List<MoneyTransfer> { income }, cancellationToken);
                await expenseSyncService.SyncRange(income.Date, income.Date, cancellationToken);
                logger.LogInformation("The income is successfully saved");
            },
            req, logger, "save an income");
    }

    [Function("GetAllIncomes")]
    public Task<IActionResult> GetAllIncomes(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get")] HttpRequest req,
        FunctionContext executionContext, CancellationToken cancellationToken)
    {
        var options = new MoneyTransferSearchOption
        {
            Mode = Mode.Income,
            DateFrom = DateOnly.TryParse(req.Query["dateFrom"], out var dateFrom) ? dateFrom : null,
            DateTo = DateOnly.TryParse(req.Query["dateTo"], out var dateTo) ? dateTo : null,
            Category = req.Query["category"].ToString(),
            SubCategory = req.Query["subCategory"].ToString(),
            Currency = string.IsNullOrEmpty(req.Query["currency"]) ? null : req.Query["currency"].ToString()
        };

        logger.LogInformation(
            "GetAllIncomes options: DateFrom={DateFrom} DateTo={DateTo} Category={Category} SubCategory={SubCategory} Currency={Currency}",
            options.DateFrom, options.DateTo, options.Category, options.SubCategory, options.Currency);

        return FunctionHttpHelpers.ExecuteGetAsync(
            async () =>
            {
                // Previously read directly from sheetIncomeRepository — inconsistent
                // with GetAllExpenses (which already read from Supabase). Now both use
                // the same source.
                var incomes = await supabaseRepository.Read(options, cancellationToken);
                logger.LogInformation("All {Count} incomes are successfully read", incomes.Count);
                return incomes.Select(Mapper.ToDto);
            },
            logger,
            "read incomes");
    }
}