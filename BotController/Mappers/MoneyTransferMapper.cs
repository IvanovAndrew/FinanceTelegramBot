using Domain;
using TelegramBot.Contracts;

namespace TelegramBot.Mappers;

public static class MoneyTransferMapper
{
    public static MoneyTransferDTO ToDto(IMoneyTransfer moneyTransfer)
    {
        return new MoneyTransferDTO
        {
            IsOutcome = !moneyTransfer.IsIncome,
            Date = moneyTransfer.Date,
            Category = moneyTransfer.Category?.Code,
            SubCategory = moneyTransfer.SubCategory?.Code,
            Shop = moneyTransfer.Shop?.Name,
            Description = moneyTransfer.Description,
            Amount = MoneyMapper.ToDto(moneyTransfer.Amount),
        };
    }
}