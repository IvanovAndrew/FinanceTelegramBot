using System.Runtime.Serialization;

namespace TelegramBot.Contracts;

[DataContract]
public class MoneyDTO
{
    [DataMember]
    public decimal Amount { get; set; }
    [DataMember]
    public string Currency { get; set; }
}