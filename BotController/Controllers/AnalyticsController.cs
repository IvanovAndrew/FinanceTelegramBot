using Application.Api;
using Domain;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using TelegramBot.Contracts;
using TelegramBot.Mappers;

namespace TelegramBot.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class AnalyticsController(IMediator mediator, ILogger<AnalyticsController> logger) : ControllerBase
{
    private readonly ILogger _logger = logger;

    [HttpGet("overview")]
    public async Task<OverviewDTO> Overview([FromQuery] string currency, [FromQuery] DateOnly? periodStart, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Fetching summary for {Currency} for the period of {PeriodStart}", currency, periodStart);
        
        var overview = await mediator.Send(new GetOverviewApiCommand()
        {
            Currency = Currency.Parse(currency),
            PeriodDate = periodStart
        }, cancellationToken);

        var accounting = overview.Accounting;

        return new OverviewDTO()
        {
            Period = new PeriodDTO()
            {
                Start = overview.Period.Start,
                End = overview.Period.End,
                DaysRemaining = accounting is { IsCurrent: false } ? 0 : overview.Period.DaysRemaining,
                PeriodStart = accounting?.Start ?? overview.Period.Start,
                PeriodEnd = accounting?.End ?? overview.Period.End,
                IsCurrent = accounting?.IsCurrent ?? true,
                PaymentOverdue = accounting?.PaymentOverdue ?? false,
            },
            Balance = MoneyMapper.ToDto(overview.Balance),
            Expenses = MoneyMapper.ToDto(overview.Expenses),
            Income = MoneyMapper.ToDto(overview.Income),
            Savings = MoneyMapper.ToDto(overview.Savings),
            Budget = BudgetSummaryMapper.ToDto(overview.Budget),
            Obligations = new ObligationsSummaryDTO()
            {
                Remaining = MoneyMapper.ToDto(overview.Obligations.Remaining),
                Upcoming = overview.Obligations.Upcoming.Select(FutureExpenseMapper.ToDto).ToList()
            },
            Forecast = new ForecastDTO(){DueDate = overview.Forecast.DueDate, Expenses = MoneyMapper.ToDto(overview.Forecast.Expenses), Balance = MoneyMapper.ToDto(overview.Forecast.Balance)}
        };
    }
    
    [HttpGet("periods")]
    public async Task<List<AccountingPeriodDTO>> GetPeriods([FromQuery] string currency, [FromQuery] int count = 12, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching {Count} salary periods in {Currency}", count, currency);

        var periods = await mediator.Send(new GetAccountingPeriodsApiCommand
        {
            Currency = Currency.Parse(currency),
            Count = count
        }, cancellationToken);

        return periods.Select(p => new AccountingPeriodDTO
        {
            Start = p.Start,
            End = p.End,
            IsCurrent = p.IsCurrent,
            PaymentOverdue = p.PaymentOverdue
        }).ToList();
    }

    [HttpGet("history/monthly")]
    public async Task<SpendingHistoryDTO> GetMonthlyAnalytics([FromQuery] string currency, [FromQuery] DateOnly start, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Fetching spending history from {Start} in {Currency}", start, currency);

        var result = await mediator.Send(new GetSpendingHistoryApiCommand
        {
            StartMonth = YearMonth.From(start),
            Currency = Currency.Parse(currency)
        }, cancellationToken);

        return new SpendingHistoryDTO
        {
            Months = result.Months.Select(m => new MonthSpendingDTO
            {
                Month = m.Month.ToDateOnly(1),
                Total = MoneyMapper.ToDto(m.Total),
                TotalOutcome = MoneyMapper.ToDto(m.OutcomeTotal),
                RealOutcomeTotal = MoneyMapper.ToDto(m.RealOutcomeTotal),
                TotalIncome = MoneyMapper.ToDto(m.IncomeTotal),
                OutcomeCategories = m.OutcomeCategories.Select(x => CategorySpendingMapper.ToDto(x, Categories.Outcome.Other.Code)).ToList(),
                IncomeCategories = m.IncomeCategories.Select(x => CategorySpendingMapper.ToDto(x, Categories.Income.Others.Code)).ToList(),
            }).ToList()
        };
    }
    
    [HttpGet("history/daily")]
    public async Task<SpendingDayHistoryDTO> GetDailyAnalytics([FromQuery] string currency, [FromQuery] DateOnly startDate, [FromQuery] DateOnly endDate, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Fetching spending history from {Start} to {End} in {Currency}", startDate, endDate, currency);

        var result = await mediator.Send(new GetSpendingDailyHistoryApiCommand
        {
            From = startDate,
            To = endDate,
            Currency = Currency.Parse(currency)
        }, cancellationToken);

        return new SpendingDayHistoryDTO
        {
            Currency = result.Currency.Name,
            Days = result.Days.Select(d => new DaySpendingDTO
            {
                Day = d.Day,
                Total = MoneyMapper.ToDto(d.Total),
                Shops = d.ShopChecks.Select(c => new ShopSpendingDTO()
                {
                    Name = c.Shop?.Name,
                    Categories = c.Categories.Select(x => CategorySpendingMapper.ToDto(x, Categories.Outcome.Other.Code)).ToList(),
                }).ToList()
            }).ToList()
        };
    }
    
    [HttpGet("daily")]
    public async Task<List<MoneyTransferDTO>> GetDayTransactions([FromQuery] string currency, [FromQuery] DateOnly start, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Fetching daily transactions for {Date} in {Currency}", start, currency);
        
        var transactions = await mediator.Send(new GetDayTransactionsRequestCommand(){
            Date = start,
            Currency = currency
        }, cancellationToken);
        
        return transactions.Select(MoneyTransferMapper.ToDto).ToList();
    }
}