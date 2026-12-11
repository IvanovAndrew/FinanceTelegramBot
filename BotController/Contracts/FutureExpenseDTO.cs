using System.Runtime.Serialization;

namespace TelegramBot.Contracts;

[DataContract]
public class FutureExpenseDTO
{
    [DataMember]
    public string Name { get; set; }
    [DataMember]
    public string Category { get; set; }
    [DataMember]
    public string Subcategory { get; set; }
    [DataMember]
    public string? Shop { get; set; }
    
    [DataMember]
    public DateOnly Start { get; set; }
    [DataMember]
    public DateOnly End { get; set; }
    [DataMember]
    public MoneyDTO Amount { get; set; }
}