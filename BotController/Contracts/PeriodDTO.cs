using System.Runtime.Serialization;

namespace TelegramBot.Contracts;

[DataContract]
public class PeriodDTO
{
    [DataMember]
    public DateOnly Start { get; set; }

    [DataMember]
    public DateOnly End { get; set; }

    [DataMember]
    public DateOnly Today { get; set; }

    [DataMember]
    public int DaysRemaining { get; set; }
}