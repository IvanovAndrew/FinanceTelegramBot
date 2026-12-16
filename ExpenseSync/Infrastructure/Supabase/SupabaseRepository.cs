using ExpenseSync.Abstractions;
using ExpenseSync.Domain;
using Microsoft.Extensions.Logging;
using SupabaseClient = Supabase.Client;
using PostgrestInterfaces = Supabase.Postgrest.Interfaces;
using Constants = Supabase.Postgrest.Constants;

namespace ExpenseSync.Infrastructure.Supabase;

public class SupabaseRepository(SupabaseClient dbClient, ILogger<SupabaseRepository> logger) : IMoneyTransferRepository
{
    public async Task<IReadOnlyList<MoneyTransfer>> Read(MoneyTransferSearchOption searchOptions, CancellationToken cancellationToken)
    {
        var categories = (await dbClient.From<CategoryDb>().Get()).Models;
        var subcategories = (await dbClient.From<SubcategoryDb>().Get()).Models;
        var currencies = (await dbClient.From<CurrencyDb>().Get()).Models;
        
        logger.LogInformation("SupabaseRepository.Read: categories: {Categories}, subcategories: {Subcategories}, currencies: {Currencies}", categories.Count, subcategories.Count, currencies.Count);

        var categoryById = categories.ToDictionary(c => c.Id);
        var subcategoryById = subcategories.ToDictionary(s => s.Id);
        var currencyById = currencies.ToDictionary(c => c.Id);

        IEnumerable<CategoryDb> candidateCategories = categories;
        var categoryFilterActive = searchOptions.Mode != Mode.All || !string.IsNullOrEmpty(searchOptions.Category);

        if (searchOptions.Mode != Mode.All)
        {
            var wantIncome = searchOptions.Mode == Mode.Income;
            candidateCategories = candidateCategories.Where(c => c.IsIncome == wantIncome);
        }
        if (!string.IsNullOrEmpty(searchOptions.Category))
        {
            candidateCategories = candidateCategories.Where(c =>
                string.Equals(c.Name, searchOptions.Category, StringComparison.InvariantCultureIgnoreCase));
        }
        var categoryIds = candidateCategories.Select(c => c.Id).ToHashSet();

        if (categoryFilterActive && categoryIds.Count == 0)
            return [];

        HashSet<int>? subcategoryIds = null;
        if (!string.IsNullOrEmpty(searchOptions.SubCategory))
        {
            var matchedSubs = subcategories
                .Where(s => !categoryFilterActive || categoryIds.Contains(s.CategoryId))
                .Where(s => string.Equals(s.Name, searchOptions.SubCategory, StringComparison.InvariantCultureIgnoreCase))
                .ToList();

            if (matchedSubs.Count == 0)
                return [];

            subcategoryIds = matchedSubs.Select(s => s.Id).ToHashSet();
            categoryIds = matchedSubs.Select(s => s.CategoryId).ToHashSet();
            categoryFilterActive = true;
        }

        int? currencyId = null;
        if (searchOptions.Currency != null)
        {
            var currency = currencies.FirstOrDefault(c =>
                string.Equals(c.Name, searchOptions.Currency, StringComparison.InvariantCultureIgnoreCase));
            if (currency == null)
                return [];
            currencyId = currency.Id;
        }

        PostgrestInterfaces.IPostgrestTable<MoneyTransferDb> query = dbClient.From<MoneyTransferDb>();

        if (categoryFilterActive)
            query = query.Filter("category_id", Constants.Operator.In, categoryIds.Select(id => (object)id).ToList());

        if (subcategoryIds != null)
            query = query.Filter("subcategory_id", Constants.Operator.In, subcategoryIds.Select(id => (object)id).ToList());

        if (currencyId != null)
            query = query.Filter("currency_id", Constants.Operator.Equals, currencyId.Value);

        if (searchOptions.DateFrom != null)
            query = query.Filter("date", Constants.Operator.GreaterThanOrEqual, searchOptions.DateFrom.Value.ToString("yyyy-MM-dd"));

        if (searchOptions.DateTo != null)
            query = query.Filter("date", Constants.Operator.LessThanOrEqual, searchOptions.DateTo.Value.ToString("yyyy-MM-dd"));

        var response = await query.Get(cancellationToken);

        return response.Models.Select(m => new MoneyTransfer
        {
            Id = m.Id,
            IsIncome = categoryById[m.CategoryId].IsIncome,
            Date = m.Date,
            Category = categoryById[m.CategoryId].Name,
            Subcategory = m.SubCategoryId.HasValue && subcategoryById.TryGetValue(m.SubCategoryId.Value, out var sub)
                ? sub.Name : null,
            Shop = m.Shop,
            Description = m.Description,
            Amount = m.Amount,
            Currency = currencyById[m.CurrencyId].Name
        }).ToList();
    }

    public async Task Write(IReadOnlyList<MoneyTransfer> moneyTransfers, CancellationToken cancellationToken)
    {
        if (moneyTransfers.Count == 0)
            return;

        var categories = (await dbClient.From<CategoryDb>().Get(cancellationToken)).Models;
        var subcategories = (await dbClient.From<SubcategoryDb>().Get(cancellationToken)).Models;
        var currencies = (await dbClient.From<CurrencyDb>().Get(cancellationToken)).Models;
        
        logger.LogInformation("SupabaseRepository.Write: categories: {Categories}, subcategories: {Subcategories}, currencies: {Currencies}", categories.Count, subcategories.Count, currencies.Count);

        int ResolveCategoryId(string name, bool isIncome, DateOnly date)
        {
            var category = categories.FirstOrDefault(c =>
                c.IsIncome == isIncome && string.Equals(c.Name, name, StringComparison.InvariantCultureIgnoreCase));
            if (category == null)
                throw new UnknownCategoryException(name, isIncome, date);
            return category.Id;
        }

        int? ResolveSubcategoryId(int categoryId, string? name, DateOnly date)
        {
            if (string.IsNullOrEmpty(name))
                return null;
            var sub = subcategories.FirstOrDefault(s =>
                s.CategoryId == categoryId && string.Equals(s.Name, name, StringComparison.InvariantCultureIgnoreCase));
            if (sub == null)
                throw new UnknownSubcategoryException(categoryId, name, date);
            return sub.Id;
        }

        int ResolveCurrencyId(string name, DateOnly date)
        {
            var currency = currencies.FirstOrDefault(c =>
                string.Equals(c.Name, name, StringComparison.InvariantCultureIgnoreCase));
            if (currency == null)
                throw new UnknownCurrencyException(name, date);
            return currency.Id;
        }

        var rows = moneyTransfers.Select(e =>
        {
            var categoryId = ResolveCategoryId(e.Category, e.IsIncome, e.Date);
            return new MoneyTransferDb
            {
                Date = e.Date,
                CategoryId = categoryId,
                SubCategoryId = ResolveSubcategoryId(categoryId, e.Subcategory, e.Date),
                Shop = string.IsNullOrEmpty(e.Shop)? null : e.Shop.Trim(),
                Description = string.IsNullOrEmpty(e.Description)? null : e.Description.Trim(),
                Amount = e.Amount,
                CurrencyId = ResolveCurrencyId(e.Currency, e.Date)
            };
        }).ToList();

        await dbClient.From<MoneyTransferDb>().Insert(rows, cancellationToken: cancellationToken);
    }

    public async Task Delete(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        await dbClient.From<MoneyTransferDb>()
            .Filter("date", Constants.Operator.GreaterThanOrEqual, from.ToString("yyyy-MM-dd"))
            .Filter("date", Constants.Operator.LessThanOrEqual, to.ToString("yyyy-MM-dd"))
            .Delete(cancellationToken: cancellationToken);
    }

    public async Task<int> Delete(IReadOnlyList<MoneyTransfer> transfers, CancellationToken cancellationToken)
    {
        if (transfers.Count == 0)
            return 0;
        
        var ids = transfers
            .Where(x => x.Id != 0)
            .Select(x => (object)x.Id)
            .ToList();

        if (ids.Count > 0)
        {
            var deleteResult = await dbClient
                .From<MoneyTransferDb>()
                .Filter("id", Constants.Operator.In, ids)
                .Delete(cancellationToken: cancellationToken);
            
            return deleteResult.Models.Count;
        }

        var categories = (await dbClient.From<CategoryDb>().Get(cancellationToken)).Models;
        var subcategories = (await dbClient.From<SubcategoryDb>().Get(cancellationToken)).Models;
        var currencies = (await dbClient.From<CurrencyDb>().Get(cancellationToken)).Models;

        int ResolveCategoryId(string name, bool isIncome, DateOnly date)
        {
            var category = categories.FirstOrDefault(c =>
                c.IsIncome == isIncome && string.Equals(c.Name, name, StringComparison.InvariantCultureIgnoreCase));
            if (category == null)
                throw new UnknownCategoryException(name, isIncome, date);
            return category.Id;
        }

        int? ResolveSubcategoryId(int categoryId, string? name, DateOnly date)
        {
            if (string.IsNullOrEmpty(name))
                return null;
            var sub = subcategories.FirstOrDefault(s =>
                s.CategoryId == categoryId && string.Equals(s.Name, name, StringComparison.InvariantCultureIgnoreCase));
            if (sub == null)
                throw new UnknownSubcategoryException(categoryId, name, date);
            return sub.Id;
        }

        int ResolveCurrencyId(string name, DateOnly date)
        {
            var currency = currencies.FirstOrDefault(c =>
                string.Equals(c.Name, name, StringComparison.InvariantCultureIgnoreCase));
            if (currency == null)
                throw new UnknownCurrencyException(name, date);
            return currency.Id;
        }

        // Build a set of unique (date, category_id, subcategory_id, shop, description, amount, currency_id) tuples
        // to delete matching rows in the database
        var dbRows = transfers.Select(t =>
        {
            var categoryId = ResolveCategoryId(t.Category, t.IsIncome, t.Date);
            return new
            {
                Date = t.Date,
                CategoryId = categoryId,
                SubCategoryId = ResolveSubcategoryId(categoryId, t.Subcategory, t.Date),
                Shop = string.IsNullOrEmpty(t.Shop) ? null : t.Shop,
                Description = string.IsNullOrEmpty(t.Description) ? null : t.Description,
                Amount = t.Amount,
                CurrencyId = ResolveCurrencyId(t.Currency, t.Date)
            };
        }).Distinct().ToList();

        int actuallyDeleted = 0;
        // Delete each unique row by matching all business fields
        foreach (var row in dbRows)
        {
            PostgrestInterfaces.IPostgrestTable<MoneyTransferDb> query = dbClient.From<MoneyTransferDb>();
            query = query.Filter("date", Constants.Operator.Equals, row.Date.ToString("yyyy-MM-dd"));
            query = query.Filter("category_id", Constants.Operator.Equals, row.CategoryId);
            
            if (row.SubCategoryId.HasValue)
                query = query.Filter("subcategory_id", Constants.Operator.Equals, row.SubCategoryId.Value);
            else
                query = query.Filter("subcategory_id", Constants.Operator.Is, "null");
            
            query = query.Filter("amount", Constants.Operator.Equals, (float) row.Amount);
            query = query.Filter("currency_id", Constants.Operator.Equals, row.CurrencyId);

            // Handle nullable string fields
            if (!string.IsNullOrEmpty(row.Shop))
                query = query.Filter("shop", Constants.Operator.Equals, row.Shop);
            else
                query = query.Filter("shop", Constants.Operator.Is, "null");

            if (!string.IsNullOrEmpty(row.Description))
                query = query.Filter("description", Constants.Operator.Equals, row.Description);
            else
                query = query.Filter("description", Constants.Operator.Is, "null");

            var deleteResponse = await query.Delete(cancellationToken: cancellationToken);
            actuallyDeleted += deleteResponse.Models.Count;
        }
        
        return actuallyDeleted;
    }
}