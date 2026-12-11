using Application.Core.Services;
using Domain;
using MediatR;

namespace Application.Api;

public record GetForecastCommand(DateOnly Date, string CurrencyCode) : IRequest<FinancialForecast>;

public class GetForecastCommandHandler(IFinancialPeriodDataService financialPeriodDataService, IForecastService forecastService, IFinancialPeriodStrategy financialPeriodStrategy) : IRequestHandler<GetForecastCommand, FinancialForecast>
{
    public async Task<FinancialForecast> Handle(GetForecastCommand request, CancellationToken cancellationToken)
    {
        var data = await financialPeriodDataService.Load(
            new YearMonth(request.Date.Year, request.Date.Month),
            Currency.Parse(request.CurrencyCode),
            cancellationToken);
        
        var financialPeriod = financialPeriodStrategy.GetPeriod(data.Incomes, DateTime.Now);
        var forecast = forecastService.Calculate(data, financialPeriod);

        return forecast;
    }
}