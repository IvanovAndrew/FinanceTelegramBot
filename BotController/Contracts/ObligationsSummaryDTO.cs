using System.Runtime.Serialization;

namespace TelegramBot.Contracts;

[DataContract]
public class ObligationsSummaryDTO
{
    [DataMember]
    public MoneyDTO Remaining { get; set; }

    [DataMember]
    public List<FutureExpenseDTO> Upcoming { get; set; }
}