using System.Net;
using System.Text.Json;
using ExpenseSync.Infrastructure;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace GoogleSpreadsheet;

public record SyncRangeRequest(DateOnly From, DateOnly To);

public class SyncFunction(ExpenseSyncService expenseSyncService, ILogger<SyncFunction> logger)
{
    [Function(nameof(SyncDaily))]
    public async Task SyncDaily([TimerTrigger("0 0 20 * * *")] TimerInfo myTimer)
    {
        logger.LogInformation("C# Timer trigger function executed at: {executionTime}", DateTime.Now);

        try
        {
            await expenseSyncService.SyncRange(DateOnly.FromDateTime(DateTime.Now), DateOnly.FromDateTime(DateTime.Now), CancellationToken.None);
        }
        catch (Exception e)
        {
            logger.LogError(e, $"Error syncing daily expenses {e.ToString()}");
        }
    }
    
    [Function(nameof(SyncWeekly))]
    public async Task SyncWeekly([TimerTrigger("0 0 0 21 * Sun")] TimerInfo myTimer)
    {
        logger.LogInformation("C# Timer trigger function executed at: {executionTime}", DateTime.Now);

        var today = DateOnly.FromDateTime(DateTime.Now);
        var weekAgo = today.AddDays(-7);

        try
        {
            await expenseSyncService.SyncRange(weekAgo, today, CancellationToken.None);
        }
        catch (Exception e)
        {
            logger.LogError(e, $"Error syncing weekly expenses {e.ToString()}");
        }
    }
    
    [Function(nameof(SyncMonthy))]
    public async Task SyncMonthy([TimerTrigger("0 0 0 1 * *")] TimerInfo myTimer)
    {
        logger.LogInformation("C# Timer trigger function executed at: {executionTime}", DateTime.Now);

        var today = DateOnly.FromDateTime(DateTime.Now);
        var monthAgo = today.AddMonths(-1);

        try
        {
            await expenseSyncService.SyncRange(monthAgo, today, CancellationToken.None);
        }
        catch (Exception e)
        {
            logger.LogError(e, $"Error syncing monthly expenses {e.ToString()}");
        }
    }
    
    [Function(nameof(SyncCustomRange))]
    public async Task<HttpResponseData> SyncCustomRange(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "sync")] HttpRequestData req)
    {
        var ct = req.FunctionContext.CancellationToken;
        logger.LogInformation("HTTP POST trigger processed a request to sync custom date range.");

        SyncRangeRequest? requestBody;
        try
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            requestBody = await JsonSerializer.DeserializeAsync<SyncRangeRequest>(req.Body, options, ct);
        }
        catch (Exception e)
        {
            return await FunctionErrorHandler.ToErrorResponseAsync(
                req,
                new ArgumentException("Invalid JSON body. Expected format: {\"from\": \"YYYY-MM-DD\", \"to\": \"YYYY-MM-DD\"}", e),
                logger,
                ct);
        }

        if (requestBody is null)
        {
            return await FunctionErrorHandler.ToErrorResponseAsync(
                req,
                new ArgumentException("Request body cannot be empty."),
                logger,
                ct);
        }

        if (requestBody.From > requestBody.To)
        {
            return await FunctionErrorHandler.ToErrorResponseAsync(
                req,
                new ArgumentException("'From' date cannot be greater than 'To' date."),
                logger,
                ct);
        }

        try
        {
            await expenseSyncService.SyncRange(requestBody.From, requestBody.To, ct);

            var okResponse = req.CreateResponse(HttpStatusCode.OK);
            await okResponse.WriteStringAsync($"Successfully synced range from {requestBody.From:yyyy-MM-dd} to {requestBody.To:yyyy-MM-dd}.", ct);
            return okResponse;
        }
        catch (Exception e)
        {
            return await FunctionErrorHandler.ToErrorResponseAsync(req, e, logger, ct);
        }
    }
}