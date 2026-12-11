using System.Runtime.Serialization;

namespace TelegramBot.Contracts;

[DataContract]
public class OverviewDTO
{
    [DataMember]
    public PeriodDTO Period { get; set; }

    [DataMember]
    public MoneyDTO Income { get; set; }

    [DataMember]
    public MoneyDTO Expenses { get; set; }

    [DataMember]
    public MoneyDTO Savings { get; set; }

    [DataMember]
    public MoneyDTO Balance { get; set; }

    [DataMember]
    public ObligationsSummaryDTO Obligations { get; set; }

    [DataMember]
    public BudgetSummaryDTO Budget { get; set; }

    [DataMember]
    public ForecastDTO Forecast { get; set; }
}