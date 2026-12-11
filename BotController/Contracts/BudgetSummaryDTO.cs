using System.Runtime.Serialization;

namespace TelegramBot.Contracts;

[DataContract]
public class BudgetSummaryDTO
{
    [DataMember]
    public MoneyDTO DailyLimit { get; set; }

    [DataMember]
    public MoneyDTO TodayOutcome { get; set; }

    [DataMember]
    public MoneyDTO RemainingToday { get; set; }
}