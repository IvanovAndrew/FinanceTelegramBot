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

    /// <summary>Salary period the totals are counted over; the end is inclusive.</summary>
    [DataMember]
    public DateOnly PeriodStart { get; set; }

    [DataMember]
    public DateOnly PeriodEnd { get; set; }

    [DataMember]
    public bool IsCurrent { get; set; }

    /// <summary>The next payment was expected already but has not arrived.</summary>
    [DataMember]
    public bool PaymentOverdue { get; set; }
}

[DataContract]
public class AccountingPeriodDTO
{
    [DataMember]
    public DateOnly Start { get; set; }

    [DataMember]
    public DateOnly End { get; set; }

    [DataMember]
    public bool IsCurrent { get; set; }

    [DataMember]
    public bool PaymentOverdue { get; set; }
}