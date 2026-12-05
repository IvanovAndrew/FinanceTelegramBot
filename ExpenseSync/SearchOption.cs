using ExpenseSync.Domain;

namespace ExpenseSync;

public enum Mode
{
    All,
    Income,
    Outcome
};

[Serializable]
public class MoneyTransferSearchOption
{
    public Mode Mode { get; set; } = Mode.All;
    public DateOnly? DateFrom { get; set; } = null;
    public DateOnly? DateTo { get; set; } = null;
    public string Category { get; set; } = string.Empty;
    public string SubCategory { get; set; } = string.Empty;
    public string? Currency { get; set; } = null;

    internal bool IsSatisfied(MoneyTransfer expense)
    {
        return 
            (Mode == Mode.All || Mode == Mode.Income && expense.IsIncome || Mode == Mode.Outcome && !expense.IsIncome) &&
            (DateFrom == null || DateFrom.Value <= expense.Date) &&
            (DateTo == null || expense.Date <= DateTo.Value) &&
            (string.IsNullOrEmpty(Category) || string.Equals(expense.Category, Category, StringComparison.InvariantCultureIgnoreCase)) &&
            (string.IsNullOrEmpty(SubCategory) || string.Equals(expense.Subcategory, SubCategory, StringComparison.InvariantCultureIgnoreCase)) &&
            (Currency == null || expense.Currency == Currency);
    }
}