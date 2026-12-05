using System.Net;
using Google;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace GoogleSpreadsheet;

// Common error handling for all Function classes — previously the same
// try/catch(GoogleApiException)/catch(Exception) was copied into 6 methods
// in GoogleSheetAzureFunction. Here — two variants, for GET (IActionResult)
// and for POST (HttpResponseData), since Azure Functions isolated worker
// does not provide a single response type for both trigger styles.

public static class FunctionHttpHelpers
{
    public static async Task<IActionResult> ExecuteGetAsync<T>(
        Func<Task<T>> action, ILogger logger, string errorContext)
    {
        try
        {
            var result = await action();
            return new OkObjectResult(result);
        }
        catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.TooManyRequests)
        {
            return new ObjectResult(new { error = "rate_limited", message = ex.Message })
            {
                StatusCode = StatusCodes.Status429TooManyRequests
            };
        }
        catch (Exception e)
        {
            logger.LogError(e, "Couldn't {ErrorContext}", errorContext);
            return new ObjectResult(e.ToString()) { StatusCode = 500 };
        }
    }

    public static async Task<HttpResponseData> ExecutePostAsync(
        Func<Task> action, HttpRequestData req, ILogger logger, string errorContext)
    {
        var response = req.CreateResponse();
        try
        {
            await action();
            response.StatusCode = HttpStatusCode.OK;
        }
        catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.TooManyRequests)
        {
            logger.LogError(ex, "Couldn't {ErrorContext}", errorContext);
            response.StatusCode = HttpStatusCode.TooManyRequests;
            await response.WriteStringAsync(ex.ToString());
        }
        catch (Exception e)
        {
            logger.LogError(e, "Couldn't {ErrorContext}", errorContext);
            response.StatusCode = HttpStatusCode.InternalServerError;
            await response.WriteStringAsync(e.ToString());
        }

        return response;
    }

    public static async Task<HttpResponseData> BadRequestResponse(HttpRequestData req, string text)
        => await ErrorResponse(req, HttpStatusCode.BadRequest, text);

    public static async Task<HttpResponseData> ErrorResponse(HttpRequestData req, HttpStatusCode code, string text)
    {
        var response = req.CreateResponse();
        response.StatusCode = code;
        await response.WriteStringAsync(text);
        return response;
    }
}