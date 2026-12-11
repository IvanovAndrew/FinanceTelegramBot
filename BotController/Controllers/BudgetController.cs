using Application.Api;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using TelegramBot.Contracts;
using TelegramBot.Mappers;

namespace TelegramBot.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class BudgetController(IMediator mediator) : ControllerBase
{
    [HttpGet("daily-limit")]
    public async Task<DailyLimitDTO> GetDailyLimit([FromQuery] DateOnly date, [FromQuery] string currencyCode, CancellationToken cancellationToken)
    {
        var dailyLimit = await mediator.Send(new GetDailyLimitCommand(date, currencyCode), cancellationToken);
        return new DailyLimitDTO()
        {
            Date = date,
            Limit = MoneyMapper.ToDto(dailyLimit.DailyMoney),
        };
    }
    
    [HttpGet("forecast")]
    public async Task<ForecastDTO> GetForecast([FromQuery] DateOnly date, [FromQuery] string currencyCode, CancellationToken cancellationToken)
    {
        var forecast = await mediator.Send(new GetForecastCommand(date, currencyCode), cancellationToken);
        return new ForecastDTO()
        {
            DueDate = forecast.DueDate,
            Expenses = MoneyMapper.ToDto(forecast.Expenses),
            Balance = MoneyMapper.ToDto(forecast.Balance)
        };
    }
}