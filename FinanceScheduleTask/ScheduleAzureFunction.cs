using Application.Bot.Statistic;
using Application.Core;
using Application.Core.Services;
using Domain;
using MediatR;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace ScheduleTask;

public class ScheduleAzureFunction(IAuthenticationService authenticationService, IMediator mediator, ILogger<ScheduleAzureFunction> logger)
{
    [Function("Schedule")]
    public async Task Run([TimerTrigger("0 0 6 1 * *")] TimerInfo myTimer)
    {
        var now = DateTime.Now;
        logger.LogInformation("C# Timer trigger function executed at: {executionTime}", now);

        var month = now.Day > 1? YearMonth.From(now) : YearMonth.From(now).Previous();
        var monthRange = new MonthRange(){From = month, To = month};

        try
        {
            var admins = await authenticationService.GetAdmins(CancellationToken.None);

            logger.LogInformation("Admins are {admins}", string.Join(", ", admins.Select(a => a.TelegramChatId)));

            logger.LogInformation("Running foreach loop");
            foreach (var admin in admins)
            {
                logger.LogInformation("Iterating the loop");

                foreach (var currency in new[]{Currency.AMD, Currency.RUR})
                {
                    var query = new StatisticsQuery(null, monthRange, null, null, currency); 
                    
                    await mediator.Send(
                        new GetStatisticMonthRequestCommand()
                        {
                            SessionId = admin.TelegramChatId,
                            Query = query
                        }, CancellationToken.None);
                    
                    await mediator.Send(
                        new StatisticDayByDayRequestCommand()
                        {
                            SessionId = admin.TelegramChatId,
                            Query = query
                        }, CancellationToken.None);
                }
            }
        }
        catch (Exception e)
        {
            logger.LogError(e.ToString());
        }
    }
}