using Domain;
using Domain.Services;
using TelegramBot.Contracts;

namespace TelegramBot.Mappers;

internal static class FutureExpenseMapper
{
    internal static FutureExpenseDTO ToDto(MissingRecurringExpense expense)
    {
        return new FutureExpenseDTO()
        {
            Name = expense.Definition.Name,
            Category = expense.Definition.Category.Code,
            Subcategory = expense.Definition.SubCategory?.Code,
            Shop = expense.Definition.Shop?.Name,
            
            Start = expense.PaymentDate.Start,
            End = expense.PaymentDate.End,
            
            Amount = MoneyMapper.ToDto(expense.ResolvedAmount?? Money.Zero(expense.ResolvedAmount?.Currency))
        };
    }
}