using System.Runtime.Serialization;

namespace TelegramBot.Contracts;

[DataContract]
public class ForecastDTO
{
    [DataMember]
    public DateOnly DueDate { get; set; }

    [DataMember]
    public MoneyDTO Expenses { get; set; }

    [DataMember]
    public MoneyDTO Balance { get; set; }
}