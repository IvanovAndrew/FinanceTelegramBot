using Application.Core.Services;
using Application.Core.Statistic;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Bot.Statistic;

public class GetBalanceStatisticCommandHandler(
    IFinancialPeriodDataService financialPeriodDataService,
    IBalanceStatisticService balanceStatisticService,
    IMediator mediator,
    ILogger<GetBalanceStatisticCommandHandler> logger) : IRequestHandler<GetBalanceStatisticCommand>
{
    public async Task Handle(GetBalanceStatisticCommand request, CancellationToken cancellationToken)
    {
        logger.LogInformation("Started {Command}", request);

        await mediator.Publish(new BalanceStatisticCollectingStarted
        {
            SessionId = request.SessionId,
        }, cancellationToken);

        try
        {
            var data = await financialPeriodDataService.Load(
                request.Query.MonthRange.From,
                request.Query.Currency,
                cancellationToken);
            
            var result = balanceStatisticService.Calculate(data, request.Query.Currency);

            // await mediator.Publish(new BalanceStatisticCalculatedEvent
            // {
            //     SessionId = request.SessionId,
            //     Currency = result.Currency,
            //     MonthBalances = result.MonthBalances,
            //     FutureExpenses = result.FutureExpenses,
            //     Saldo = result.Saldo,
            //     TodayOutcome = result.TodayOutcome,
            //     MonthRange = result.MonthRange,
            //     PeriodLeft = result.FinancialPeriod,
            // }, cancellationToken);
        }
        catch (NoFinanceDataException)
        {
            await mediator.Publish(new NeitherIncomesNotOutcomesFoundEvent
            {
                SessionId = request.SessionId,
            }, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            await mediator.Publish(new LongOperationCanceledEvent
            {
                SessionId = request.SessionId
            }, cancellationToken);
        }

        logger.LogInformation("Finished");
    }
}