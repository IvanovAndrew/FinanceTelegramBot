using System.Runtime.Serialization;

namespace TelegramBot.Contracts;

[DataContract]
public class DailyLimitDTO
{
    [DataMember]
    public DateOnly Date { get; set; }

    [DataMember]
    public MoneyDTO Limit { get; set; }
}