namespace Domain.Services;

public class DailyBudget(
    Money dailyMoney,
    Money todayOutcome)
{
    public Money DailyMoney { get; } = dailyMoney;
    public Money TodayOutcome { get; } = todayOutcome;
    public Money TodayRemaining => DailyMoney - TodayOutcome;
}