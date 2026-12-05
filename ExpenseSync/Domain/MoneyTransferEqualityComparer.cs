namespace ExpenseSync.Domain;

/// <summary>
/// Compares MoneyTransfer instances by all business fields (excluding any generated ID).
/// Two transfers are equal when every field matches.
/// </summary>
public sealed class MoneyTransferEqualityComparer : IEqualityComparer<MoneyTransfer>
{
    public static readonly MoneyTransferEqualityComparer Instance = new();

    public bool Equals(MoneyTransfer? x, MoneyTransfer? y)
    {
        if (ReferenceEquals(x, y)) return true;
        if (x is null || y is null) return false;

        return x.IsIncome == y.IsIncome
            && x.Date == y.Date
            && x.Amount == y.Amount
            && string.Equals(x.Category, y.Category, StringComparison.InvariantCultureIgnoreCase)
            && string.Equals(x.Subcategory, y.Subcategory, StringComparison.InvariantCultureIgnoreCase)
            && string.Equals(x.Shop, y.Shop, StringComparison.InvariantCultureIgnoreCase)
            && string.Equals(x.Description, y.Description, StringComparison.InvariantCultureIgnoreCase)
            && string.Equals(x.Currency, y.Currency, StringComparison.InvariantCultureIgnoreCase);
    }

    public int GetHashCode(MoneyTransfer obj)
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + obj.IsIncome.GetHashCode();
            hash = hash * 31 + obj.Date.GetHashCode();
            hash = hash * 31 + obj.Amount.GetHashCode();
            hash = hash * 31 + (obj.Category?.IndexOfInvariantIgnoreCaseHash() ?? 0);
            hash = hash * 31 + (obj.Subcategory?.IndexOfInvariantIgnoreCaseHash() ?? 0);
            hash = hash * 31 + (obj.Shop?.IndexOfInvariantIgnoreCaseHash() ?? 0);
            hash = hash * 31 + (obj.Description?.IndexOfInvariantIgnoreCaseHash() ?? 0);
            hash = hash * 31 + (obj.Currency?.IndexOfInvariantIgnoreCaseHash() ?? 0);
            return hash;
        }
    }
}

internal static class StringHashExtensions
{
    public static int IndexOfInvariantIgnoreCaseHash(this string s)
    {
        // Case-insensitive hash for string fields
        unchecked
        {
            int hash = 23;
            foreach (char c in s.ToLowerInvariant())
            {
                hash = hash * 31 + c;
            }
            return hash;
        }
    }
}
