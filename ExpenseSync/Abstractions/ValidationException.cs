namespace ExpenseSync.Abstractions;

public abstract class ValidationException : Exception
{
    protected ValidationException(string message) : base(message)
    {
    }
}

public class UnknownCategoryException : ValidationException
{
    public string Category { get; }
    public DateOnly Date { get; }

    public UnknownCategoryException(string category, bool isIncome, DateOnly date)
        : base($"Unknown category '{category}' (isIncome={isIncome}, date={date})")
    {
        Category = category;
        Date = date;
    }
}

public class UnknownSubcategoryException : ValidationException
{
    public int CategoryId { get; }
    public DateOnly Date { get; }

    public UnknownSubcategoryException(int categoryId, string subcategory, DateOnly date)
        : base($"Unknown subcategory '{subcategory}' for category {categoryId} (date={date})")
    {
        CategoryId = categoryId;
        Date = date;
    }
}

public class UnknownCurrencyException : ValidationException
{
    public string Currency { get; }
    public DateOnly Date { get; }

    public UnknownCurrencyException(string currency, DateOnly date) : base($"Unknown currency '{currency}' (date={date})")
    {
        Currency = currency;
        Date = date;
    }
}