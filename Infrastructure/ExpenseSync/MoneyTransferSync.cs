using System.Text.Json;
using Application.Core;
using Domain;
using Microsoft.Extensions.Logging;
using Refit;

namespace Infrastructure.ExpenseSync;

public class MoneyTransferSync(IMoneyTransferSyncApi api, ILogger<MoneyTransferSync> logger) : IMoneyTransferSync
{
    public async Task<Result<bool>> Sync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        logger.LogInformation("Syncing money transfers from {From} to {To}", from, to);

        try
        {
            await api.Sync(new SyncRequestDto(from, to), cancellationToken);
            return Result<bool>.Success(true);
        }
        catch (ApiException apiEx)
        {
            var message = await ExtractErrorMessageAsync(apiEx, cancellationToken);
            logger.LogError(apiEx, "Sync API failed ({StatusCode}): {ErrorMessage}", apiEx.StatusCode, message);
            return Result<bool>.Failure(message);
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error syncing money transfers");
            return Result<bool>.Failure(e.Message);
        }
    }

    private static async Task<string> ExtractErrorMessageAsync(ApiException apiEx, CancellationToken ct)
    {
        // 1. Try to deserialize the JSON error response directly via Refit
        if (apiEx.HasContent)
        {
            try
            {
                var parsed = await apiEx.GetContentAsAsync<ApiErrorResponse>();
                if (!string.IsNullOrWhiteSpace(parsed?.Message))
                {
                    return string.IsNullOrWhiteSpace(parsed.TraceId)
                        ? parsed.Message
                        : $"{parsed.Message} (TraceId: {parsed.TraceId})";
                }
            }
            catch (JsonException)
            {
                // Response body is not JSON — fall back to reading it as plain text
            }
            catch (ObjectDisposedException)
            {
                // Content stream was already read and disposed — fall back to apiEx.Content
            }
        }

        // 2. If plain text was returned or content is already cached in apiEx.Content
        var rawContent = apiEx.Content;
        if (string.IsNullOrWhiteSpace(rawContent) && apiEx.HasContent)
        {
            try
            {
                rawContent = await apiEx.GetContentAsAsync<string>();
            }
            catch
            {
                // Ignore errors on repeated stream reads
            }
        }

        if (!string.IsNullOrWhiteSpace(rawContent))
            return rawContent.Trim();

        // 3. Fallback when the response body is empty (e.g., proxy/host failure without payload)
        return $"HTTP {(int)apiEx.StatusCode} ({apiEx.StatusCode}): {apiEx.Message}";
    }
}