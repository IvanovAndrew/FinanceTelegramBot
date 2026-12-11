using Domain;
using TelegramBot.Contracts;

namespace TelegramBot.Mappers;

public static class ShopExpensesMapper
{
    public static TransactionDto ToDto(Transaction transaction)
    {
        return new TransactionDto()
        {
            Date = transaction.Date,
            Shop = transaction.Shop.Name,
            Total = MoneyMapper.ToDto(transaction.Total),
            
            Positions = transaction.Positions.Select(MoneyTransferMapper.ToDto).ToList()
        };
    }
}