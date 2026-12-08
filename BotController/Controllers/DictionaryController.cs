using Microsoft.AspNetCore.Mvc;

namespace TelegramBot.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class DictionaryController : ControllerBase
{
    [HttpGet("categories")]
    public List<Contracts.CategoryDTO> GetCategories(bool isOutcome, bool includeOutdated = false)
    {
        IReadOnlyList<Domain.Category> categories;
        
        if (isOutcome)
        {
            categories = includeOutdated? Domain.Categories.Outcome.All : Domain.Categories.Outcome.Actual; 
        }
        else
        {
            categories = Domain.Categories.Income.All;
        }
        
        return 
        [
            .. categories.Select(c => new Contracts.CategoryDTO()
            {
                Code = c.Code,
                Name = c.ShortName?? c.Name,
                SubCategories =
                [
                    .. c.Subcategories.Select(sc => new Contracts.SubCategoryDTO()
                    {
                        Code = sc.Code,
                        Name = sc.ShortName ?? sc.Name,
                    })
                ],
                IsPopular = Domain.Categories.Outcome.Popular.Contains(c)
            })
        ];
    }
    
    [HttpGet("currencies")]
    public List<Contracts.CurrencyDTO> GetCurrencies()
    {
        return
        [
            .. Domain.Currency.GetAvailableCurrencies().Select(c => new Contracts.CurrencyDTO()
            {
                Name = c.Name,
                Symbol = c.Symbol,
                Format = c.Format,
                IsPopular = c.IsPopular
            })
        ];
    }
}