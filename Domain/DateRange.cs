namespace Domain;

public interface IDateRange
{
    bool IsInRange(DateOnly date);
}

/// <summary>Inclusive range of days.</summary>
public sealed record DateRange(DateOnly From, DateOnly To) : IDateRange
{
    public bool IsInRange(DateOnly date) => From <= date && date <= To;
}
