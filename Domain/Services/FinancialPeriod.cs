namespace Domain.Services;

public record FinancialPeriod
{
    public DateOnly Start { get; }
    public DateOnly End { get; }
    public bool IncludeStart { get; }

    public FinancialPeriod(DateOnly start, DateOnly end, bool includeStart = true)
    {
        if (end < start) 
            throw new ArgumentException("End date cannot be before start date.");
            
        Start = start;
        End = end;
        IncludeStart = includeStart;
    }

    public int DaysRemaining => 
        Math.Max(1, (End.DayNumber - Start.DayNumber) + (IncludeStart ? 1 : 0));
    
    public bool Includes(DateOnly date) => Start <= date && date <= End;
}