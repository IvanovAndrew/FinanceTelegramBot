using Application.Api;
using Domain;
using TelegramBot.Contracts;

namespace TelegramBot.Mappers;

public static class CategorySpendingMapper
{
    public static CategorySpendingDTO ToDto(CategorySpending categorySpending, string defaultCategoryCode = "")
    {
        return new CategorySpendingDTO
        {
            Category = categorySpending.Category?.Code ?? defaultCategoryCode,
            Total = MoneyMapper.ToDto(categorySpending.Total),
            SubCategories = (categorySpending.SubCategories ?? []).Select(s => new SubCategorySpendingDTO
            {
                SubCategory = s.SubCategory?.Code ?? string.Empty,
                Total = MoneyMapper.ToDto(s.Total)
            }).ToList()
        };
    }
}