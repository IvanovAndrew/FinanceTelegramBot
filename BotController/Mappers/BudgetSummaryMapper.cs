using Domain.Services;
using TelegramBot.Contracts;

namespace TelegramBot.Mappers;

public static class BudgetSummaryMapper
{
    public static BudgetSummaryDTO ToDto(DailyBudget dailyBudget)
    {
        return new BudgetSummaryDTO
        {
            DailyLimit = MoneyMapper.ToDto(dailyBudget.DailyMoney),
            TodayOutcome = MoneyMapper.ToDto(dailyBudget.TodayRemaining),
            RemainingToday = MoneyMapper.ToDto(dailyBudget.TodayRemaining),
        };
    }
}