using Domain.Services;

namespace Domain;

public sealed record Overview(
    FinancialPeriod Period,
    Money Income,
    Money Expenses,
    Money Savings,
    Money Balance,
    ObligationsSummary Obligations,
    DailyBudget Budget,
    FinancialForecast Forecast,
    AccountingPeriod? Accounting = null);
    
    
public sealed record ObligationsSummary(
    Money Remaining,
    IReadOnlyCollection<MissingRecurringExpense> Upcoming);
    
public sealed record FinancialForecast(
    DateOnly DueDate,
    Money Expenses,
    Money Balance);