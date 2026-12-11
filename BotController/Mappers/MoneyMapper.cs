using Domain;
using TelegramBot.Contracts;

namespace TelegramBot.Mappers;

internal static class MoneyMapper
{
    internal static MoneyDTO ToDto(Money money)
    {
        return new MoneyDTO
        {
            Amount = money.Amount,
            Currency = money.Currency.Name
        };
    }
}