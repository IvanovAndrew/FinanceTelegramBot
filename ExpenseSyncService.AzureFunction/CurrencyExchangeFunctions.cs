using ExpenseSync;
using ExpenseSync.Abstractions;
using ExpenseSync.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace GoogleSpreadsheet;

public class CurrencyExchangeFunctions(
    ISheetRepository<CurrencyExchange> currencyExchangeRepository,
    ILogger<CurrencyExchangeFunctions> logger)
{
    [Function("GetCurrencyExchanges")]
    public Task<IActionResult> GetCurrencyExchanges(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get")] HttpRequest req,
        FunctionContext executionContext, CancellationToken cancellationToken)
    {
        var options = new MoneyTransferSearchOption
        {
            DateFrom = DateOnly.TryParse(req.Query["dateFrom"], out var dateFrom) ? dateFrom : null,
            DateTo = DateOnly.TryParse(req.Query["dateTo"], out var dateTo) ? dateTo : null,
            Currency = string.IsNullOrEmpty(req.Query["currency"]) ? null : req.Query["currency"].ToString()
        };

        logger.LogInformation(
            "GetCurrencyExchanges options: DateFrom={DateFrom} DateTo={DateTo} Currency={Currency}",
            options.DateFrom, options.DateTo, options.Currency);

        return FunctionHttpHelpers.ExecuteGetAsync(
            async () =>
            {
                var exchanges = await currencyExchangeRepository.Read(options, cancellationToken);
                logger.LogInformation("All {Count} currency exchanges are successfully read", exchanges.Count);
                return exchanges.Select(Mapper.ToCurrencyExchangeDto);
            },
            logger,
            "read currency exchanges");
    }
}