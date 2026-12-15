using Domain;
using TelegramBot.Contracts;

namespace TelegramBot.Mappers;

public static class ShopExpensesMapper
{
    public static TransactionDto ToDto(Transaction transaction, bool negate = false)
    {
        var money = transaction.Total;
        if (negate)
        {
            money = new Money() { Amount = -money.Amount, Currency = money.Currency };
        }
        
        return new TransactionDto()
        {
            Date = transaction.Date,
            Shop = transaction.Shop.Name,
            Total = MoneyMapper.ToDto(money),
            
            Positions = transaction.Positions.Select(MoneyTransferMapper.ToDto).ToList()
        };
    }
}