using Domain.Services;

namespace Domain.Test;

public class RecurringExpensesServiceTest
{
    [Fact]
    public void Weekly_PaidThisWeek_ReportsOnlyFutureWeeks()
    {
        var today = new DateOnly(2026, 9, 15);
        var def = Psychologist(new Schedule.Weekly(DayOfWeek.Thursday), new AmountRule.Fixed(Rur(3000)));
        var history = new[] { Paid(def, today, Rur(3000)) };

        var result = Execute([def], history, today);

        Assert.Equal(
            [PaymentDateRange.On(new(2026, 9, 17)), PaymentDateRange.On(new(2026, 9, 24))],
            result.Select(m => m.PaymentDate));
    }

    [Fact]
    public void Weekly_NothingPaid_ReportsCurrentAndFutureWeeks()
    {
        var today = new DateOnly(2026, 9, 15);
        var def = Psychologist(new Schedule.Weekly(DayOfWeek.Thursday), new AmountRule.Fixed(Rur(3000)));

        var result = Execute([def], [], today);

        Assert.Equal(
            [PaymentDateRange.On(new(2026, 9, 10)), PaymentDateRange.On(new(2026, 9, 17)), PaymentDateRange.On(new(2026, 9, 24))],
            result.Select(m => m.PaymentDate));
    }
    
    [Fact]
    public void PriorPeriod_SumsOnlyMatchingCurrencyOfPreviousMonth()
    {
        var def = Pool(new Schedule.Monthly(new MonthDay.Unspecified()), new AmountRule.PriorPeriod(Currency.AMD));
        var history = new[]
        {
            Paid(def, new(2026, 8, 10), Amd(5000)),
            Paid(def, new(2026, 8, 20), Amd(3000)),
            Paid(def, new(2026, 8, 15), Rur(2000)),   // чужая валюта
        };

        var result = Execute([def], history, new DateOnly(2026, 9, 5));

        var m = Assert.Single(result);
        Assert.Equal(Amd(8000), m.ResolvedAmount);
        Assert.Equal(new PaymentDateRange(new(2026, 9, 1), new(2026, 9, 30)), m.PaymentDate);
    }
    
    [Theory]
    [InlineData("2026-09-09", true)]   // за день до окна: текущий период не оплачен
    [InlineData("2026-09-10", false)]  // From
    [InlineData("2026-09-16", false)]  // To
    public void Weekly_PaymentOnWindowBoundary(string paidOn, bool currentWindowMissing)
    {
        var today = new DateOnly(2026, 9, 15);
        var def = Psychologist(new Schedule.Weekly(DayOfWeek.Thursday), new AmountRule.Fixed(Rur(3000)));
        var result = Execute([def], [Paid(def, DateOnly.Parse(paidOn), Rur(3000))], today);

        Assert.Equal(currentWindowMissing,
            result.Any(m => m.PaymentDate == PaymentDateRange.On(new(2026, 9, 10))));
    }
    
    [Theory]
    [InlineData("2026-09-10", "2026-09-10", "2026-09-16")]  // today = день платежа
    [InlineData("2026-09-16", "2026-09-10", "2026-09-16")]  // последний день окна
    [InlineData("2026-09-17", "2026-09-17", "2026-09-23")]
    public void Weekly_Thursday_CurrentPeriod(string today, string from, string to) =>
        Assert.Equal(new PeriodRange(DateOnly.Parse(from), DateOnly.Parse(to)),
            RecurringPeriodCalculator.CurrentPeriod(new Schedule.Weekly(DayOfWeek.Thursday), DateOnly.Parse(today)));

    [Theory]
    [InlineData("2026-09-03", "2026-09-03", "2026-09-16")]
    [InlineData("2026-09-17", "2026-09-17", "2026-09-30")]
    [InlineData("2026-08-30", "2026-08-20", "2026-09-02")]  // today < anchor
    public void Biweekly_WithAnchor_CurrentPeriod(string today, string from, string to) =>
        Assert.Equal(new PeriodRange(DateOnly.Parse(from), DateOnly.Parse(to)),
            RecurringPeriodCalculator.CurrentPeriod(
                new Schedule.Biweekly(null, new DateOnly(2026, 9, 3)), DateOnly.Parse(today)));

    private IReadOnlyList<MissingRecurringExpense> Execute(IReadOnlyCollection<RecurringExpenseDefinition> definitions,
        IEnumerable<Outcome> allExpenses,
        DateOnly today)
    {
        return (new RecurringExpensesService()).GetMissingRecurringExpenses(definitions, allExpenses, today);
    }
    
    private static Money Amd(decimal a) => new() { Amount = a, Currency = Currency.AMD };
    private static Money Rur(decimal a) => new() { Amount = a, Currency = Currency.RUR };

    private static RecurringExpenseDefinition Pool(Schedule schedule, AmountRule amount) => new(
        "Abonement", Categories.Outcome.Hobby,
        Categories.Outcome.Hobby.GetSubcategoryByName("Sport"),
        Shop.Create("RAU Pool"), schedule, amount);
    
    private static RecurringExpenseDefinition Psychologist(Schedule schedule, AmountRule amount) => new(
        "Abonement", Categories.Outcome.Psycologist, null,
        null, schedule, amount);

    private static Outcome Paid(RecurringExpenseDefinition d, DateOnly date, Money amount) => new()
    {
        Date = date, Category = d.Category, SubCategory = d.SubCategory, Shop = d.Shop, Amount = amount
    };
}