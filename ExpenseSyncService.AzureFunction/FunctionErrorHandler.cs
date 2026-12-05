using System.Net;
using System.Text.Json.Serialization;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace GoogleSpreadsheet;

public sealed record ApiErrorResponse
{
    [JsonPropertyName("message")]
    public required string Message { get; init; }

    [JsonPropertyName("traceId")]
    public string? TraceId { get; init; }
}

public static class FunctionErrorHandler
{
    public static async Task<HttpResponseData> ToErrorResponseAsync(
        HttpRequestData req,
        Exception ex,
        ILogger logger,
        CancellationToken ct = default)
    {
        var traceId = req.FunctionContext.InvocationId;
        var statusCode = MapStatusCode(ex);

        var payload = new ApiErrorResponse
        {
            Message = ex.Message,
            TraceId = traceId
        };

        if ((int)statusCode >= 500)
            logger.LogError(ex, "Unhandled error ({StatusCode}) TraceId={TraceId}: {Message}", (int)statusCode, traceId, payload.Message);
        else
            logger.LogWarning(ex, "Validation/client error ({StatusCode}) TraceId={TraceId}: {Message}", (int)statusCode, traceId, payload.Message);

        var response = req.CreateResponse(statusCode);
        await response.WriteAsJsonAsync(payload, ct);
        return response;
    }

    private static HttpStatusCode MapStatusCode(Exception ex) => ex switch
    {
        ArgumentException or FormatException => HttpStatusCode.BadRequest,
        _ => HttpStatusCode.InternalServerError
    };
}