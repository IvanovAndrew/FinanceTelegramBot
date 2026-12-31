using Application.Core.Services;
using Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Api;

public record GetOverviewApiCommand : IRequest<Overview>
{
    /// <summary>Any day inside the wanted salary period; null: the current period.</summary>
    public DateOnly? PeriodDate { get; init; }
    public Currency Currency { get; init; }
}

public class GetOverviewApiCommandHandler(IOverviewService overviewService, IDateTimeService dateTimeService, ILogger<GetOverviewApiCommandHandler> logger)
    : IRequestHandler<GetOverviewApiCommand, Overview>
{
    public async Task<Overview> Handle(GetOverviewApiCommand request,
        CancellationToken cancellationToken)
    {
        var result = await overviewService.Calculate(request.PeriodDate, dateTimeService.Now(), request.Currency, cancellationToken);
        logger.LogInformation("Overview for {request} calculated successfully.", request);
        return result;
    }
}