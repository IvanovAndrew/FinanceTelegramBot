using Application.Core.Services;
using Domain;
using Domain.Services;
using MediatR;

namespace Application.Api;

public record GetDailyLimitCommand(DateOnly Date, string CurrencyCode) : IRequest<DailyBudget>;

public class GetDailyLimitCommandHandler(IFinancialPeriodDataService financialPeriodDataService, IObligationsService obligationsService, IFinancialPeriodStrategy financialPeriodStrategy, IDailyBudgetService dailyBudgetService) : IRequestHandler<GetDailyLimitCommand, DailyBudget>
{
    public async Task<DailyBudget> Handle(GetDailyLimitCommand request, CancellationToken cancellationToken)
    {
        var data = await financialPeriodDataService.Load(
            new YearMonth(request.Date.Year, request.Date.Month),
            Currency.Parse(request.CurrencyCode),
            cancellationToken);
        
        var obligations = obligationsService.Calculate(data, data.Today);
        
        var financialPeriod = financialPeriodStrategy.GetPeriod(data.Incomes, DateTime.Now);
        var dailyLimit = dailyBudgetService.Calculate(data, financialPeriod, obligations);

        return dailyLimit;
    }
}