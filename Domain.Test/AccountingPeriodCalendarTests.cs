using Domain.Services;

namespace Domain.Test;

public class AccountingPeriodCalendarTests
{
    private static DateOnly D(int y, int m, int d) => new(y, m, d);

    private static Income Pay(Category category, DateOnly date, Currency? currency = null) => new()
    {
        Date = date,
        Category = category,
        Amount = new Money { Amount = 1000m, Currency = currency ?? Currency.AMD },
    };

    private static Income Salary(DateOnly date) => Pay(Categories.Income.Salary, date);

    private static AccountingPeriodCalendar Calendar() => new(new Anchors(), new WorkingDays());

    private sealed class Anchors : IPeriodAnchorProvider
    {
        public PeriodAnchor? GetAnchor(Currency currency) =>
            currency == Currency.AMD ? new PeriodAnchor(["Salary"], 1, HolidayShift.Next)
            : currency == Currency.RUR ? new PeriodAnchor(["Rent"], 10)
            : null;
    }

    private sealed class WorkingDays : IWorkingDayCalendar
    {
        public bool IsWorkingDay(DateOnly day) =>
            day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !(day.Month == 1 && day.Day is 1 or 2 or 6);
    }

    [Fact]
    public void Salary_paid_early_for_the_next_month_opens_that_months_period()
    {
        // 1 Jan is a day off, the salary came on 30 Dec
        var periods = Calendar().Build([Salary(D(2026, 12, 1)), Salary(D(2026, 12, 30))], Currency.AMD, D(2026, 12, 31), D(2026, 10, 1));

        var current = periods[^1];
        Assert.True(current.IsCurrent);
        Assert.Equal(D(2026, 12, 30), current.Start);
        Assert.Equal(D(2027, 1, 31), current.End); // next payday 1 Feb
        Assert.False(current.PaymentOverdue);
        Assert.Equal(new AccountingPeriod(D(2026, 12, 1), D(2026, 12, 29), false), periods[^2]);
    }

    [Fact]
    public void Salary_that_is_late_moves_the_end_to_the_following_payday()
    {
        // expected on 4 Jan (1 Jan is a day off), not paid yet on 6 Jan
        var periods = Calendar().Build([Salary(D(2026, 12, 1))], Currency.AMD, D(2027, 1, 6), D(2026, 10, 1));

        var current = periods[^1];
        Assert.Equal(D(2026, 12, 1), current.Start);
        Assert.Equal(D(2027, 1, 31), current.End);
        Assert.True(current.PaymentOverdue);
    }

    [Fact]
    public void Payday_itself_without_the_income_counts_as_late()
    {
        var current = Calendar().Build([Salary(D(2026, 12, 1))], Currency.AMD, D(2027, 1, 4), D(2026, 10, 1))[^1];

        Assert.True(current.Includes(D(2027, 1, 4)));
        Assert.True(current.PaymentOverdue);
    }

    [Fact]
    public void Salary_paid_on_the_shifted_day_closes_the_previous_period()
    {
        var periods = Calendar().Build([Salary(D(2026, 12, 1)), Salary(D(2027, 1, 4))], Currency.AMD, D(2027, 1, 5), D(2026, 10, 1));

        Assert.Equal(new AccountingPeriod(D(2026, 12, 1), D(2027, 1, 3), false), periods[^2]);
        Assert.Equal(new AccountingPeriod(D(2027, 1, 4), D(2027, 1, 31), true), periods[^1]);
    }

    [Fact]
    public void A_bonus_does_not_open_a_period()
    {
        var periods = Calendar().Build(
            [Salary(D(2026, 11, 3)), Salary(D(2026, 12, 1)), Pay(Categories.Income.Bonus, D(2026, 12, 20))],
            Currency.AMD, D(2026, 12, 25), D(2026, 11, 1));

        Assert.Equal(D(2026, 12, 1), periods[^1].Start);
    }

    [Fact]
    public void Rent_is_the_anchor_for_a_currency_without_salary()
    {
        var rent = new[] { D(2026, 10, 10), D(2026, 11, 9), D(2026, 12, 10) }
            .Select(d => Pay(Categories.Income.Rent, d, Currency.RUR));

        var periods = Calendar().Build(rent.Append(Salary(D(2026, 12, 1))), Currency.RUR, D(2026, 12, 16), D(2026, 10, 1));

        Assert.Equal(
            [D(2026, 10, 10), D(2026, 11, 9), D(2026, 12, 10)],
            periods.Select(p => p.Start).ToArray());
        Assert.Equal(D(2027, 1, 9), periods[^1].End);
    }

    [Fact]
    public void Currency_without_an_anchor_gets_calendar_months()
    {
        var periods = Calendar().Build([], Currency.USD, D(2026, 12, 16), D(2026, 10, 1));

        Assert.Equal(
            [new AccountingPeriod(D(2026, 10, 1), D(2026, 10, 31), false),
             new AccountingPeriod(D(2026, 11, 1), D(2026, 11, 30), false),
             new AccountingPeriod(D(2026, 12, 1), D(2026, 12, 31), true)],
            periods.ToArray());
    }

    [Fact]
    public void Currency_with_an_anchor_but_no_payments_falls_back_to_months()
    {
        var periods = Calendar().Build([], Currency.AMD, D(2026, 12, 16), D(2026, 12, 1));

        Assert.Equal(new AccountingPeriod(D(2026, 12, 1), D(2026, 12, 31), true), periods.Single());
    }
}
