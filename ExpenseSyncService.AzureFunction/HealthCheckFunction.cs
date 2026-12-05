using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace GoogleSpreadsheet;

public class HealthCheckFunction(ILogger<HealthCheckFunction> logger)
{
    [Function(nameof(HealthCheck))]
    public Task<IActionResult> HealthCheck(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get")] HttpRequest req,
        FunctionContext executionContext, CancellationToken cancellationToken)
    {
        logger.LogInformation("{FunctionName} is run", nameof(HealthCheck));
        return Task.FromResult<IActionResult>(new OkObjectResult(true));
    }
}