namespace ExpenseSync.Infrastructure.GoogleSpreadsheet;

public record struct CellData
{
    public bool Filled { get; init; }
    public string? Value { get; init;}
}