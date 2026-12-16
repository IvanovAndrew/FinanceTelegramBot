using System.Globalization;
using ExpenseSync.Abstractions;
using ExpenseSync.Domain;
using ExpenseSync.Infrastructure.GoogleSpreadsheet;
using GoogleSheetWriter;
using Microsoft.Extensions.Logging;

namespace ExpenseSync.Infrastructure;

public class ExpenseSheetRepository : IMoneyTransferRepository
{
    private static readonly SemaphoreSlim _semaphore = new(1, 1);
    private readonly IGoogleService _googleService;
    private readonly SheetRowReader _reader;
    private readonly SheetOptions _options;
    private readonly CategoryToListMappingOptions _categoryMapping;
    private readonly CultureInfo _culture = new("ru-RU");

    public ExpenseSheetRepository(
        IGoogleService googleService,
        SheetOptions options,
        CategoryToListMappingOptions categoryMapping,
        ILogger<ExpenseSheetRepository> logger)
    {
        _googleService = googleService;
        _reader = new SheetRowReader(googleService, logger);
        _options = options;
        _categoryMapping = categoryMapping;
    }

    public async Task<IReadOnlyList<MoneyTransfer>> Read(MoneyTransferSearchOption searchOptions, CancellationToken cancellationToken)
    {
        var factory = new SheetRowFactory(_culture);

        var lists = new[] { _options.EveryDayExpenses, _options.FlatInfo, _options.BigDealInfo };

        var requests = lists
            .Select(info => new SheetReadRequest<MoneyTransfer>(
                info.ListName,
                info.DateColumn,
                info.GetLastExcelColumn(),
                info.DateRowResolver,
                searchOptions.DateFrom,
                cells => factory.CreateMoneyTransfer(info, cells, isIncome: false),
                searchOptions.IsSatisfied))
            .ToList();

        var resultsByList = await _reader.ReadRowsBatch(requests, cancellationToken);

        return resultsByList.Values.SelectMany(m => m).ToList();
    }

    public async Task Write(IReadOnlyList<MoneyTransfer> moneyTransfers, CancellationToken cancellationToken)
    {
        if (moneyTransfers.Count == 0) return;

        if (!_categoryMapping.CategoryToList.TryGetValue(moneyTransfers[0].Category, out string listName))
        {
            listName = _categoryMapping.DefaultCategory;
        }

        ListInfo listInfo = _options.EveryDayExpenses;
        if (listName == _options.FlatInfo.ListName)
        {
            listInfo = _options.FlatInfo;
        }
        else if (listName == _options.BigDealInfo.ListName)
        {
            listInfo = _options.BigDealInfo;
        }
        else if (listName == _options.CurrencyConversion.ListName)
        {
            // Reminder from last time: CurrencyConversion is CurrencyExchangeListInfo, not
            // ListInfo, so there's no place to write MoneyTransfer here. If this condition
            // is triggered, the calling code should have used ISheetRepository<CurrencyExchange>.
            throw new InvalidOperationException(
                "Currency exchange entries must be saved via ISheetRepository<CurrencyExchange>, not IMoneyTransferRepository.");
        }

        await _semaphore.WaitAsync(TimeSpan.FromMinutes(1), cancellationToken);
        try
        {
            int row = await _reader.GetNumberFilledRows(listInfo.ListName, cancellationToken) + 1;
            cancellationToken.ThrowIfCancellationRequested();

            string range = _reader.BuildRange(listInfo.ListName, listInfo.GetFirstExcelColumn(), listInfo.GetLastExcelColumn(), row, moneyTransfers.Count);

            var excelRowValues = FillExcelRows(moneyTransfers, listInfo, row);

            await _googleService.UpdateSheetAsync(range, excelRowValues, cancellationToken);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public Task Delete(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        throw new InvalidOperationException("Delete operation is not supported for Google Sheet");
    }

    public Task Delete(IReadOnlyList<MoneyTransfer> transfers, CancellationToken cancellationToken)
    {
        throw new InvalidOperationException("Delete operation is not supported for Google Sheet");
    }

    private List<IList<object>> FillExcelRows(IReadOnlyList<MoneyTransfer> expenses, ListInfo listInfo, int firstRow)
    {
        var firstExcelColumn = listInfo.GetFirstExcelColumn();
        var lastExcelColumn = listInfo.GetLastExcelColumn();
        var count = ExcelColumn.DifferenceBetween(lastExcelColumn, firstExcelColumn) + 1;

        var result = new List<IList<object>>(expenses.Count);

        for (int i = 0; i < expenses.Count; i++)
        {
            var excelRowValues = new List<object>();
            var expense = expenses[i];
            var row = firstRow + i;

            for (int j = 0; j < count; j++)
            {
                excelRowValues.Add(null);
            }

            if (listInfo.YearColumn is not null)
                excelRowValues[ExcelColumn.DifferenceBetween(listInfo.YearColumn, firstExcelColumn)] = $"=YEAR({listInfo.DateColumn}{row})";

            if (listInfo.MonthColumn is not null)
                excelRowValues[ExcelColumn.DifferenceBetween(listInfo.MonthColumn, firstExcelColumn)] = $"=MONTH({listInfo.DateColumn}{row})";

            if (listInfo.DateColumn is not null)
                excelRowValues[ExcelColumn.DifferenceBetween(listInfo.DateColumn, firstExcelColumn)] = expense.Date.ToString("dd.MM.yyyy");

            if (listInfo.CategoryColumn is not null)
                excelRowValues[ExcelColumn.DifferenceBetween(listInfo.CategoryColumn, firstExcelColumn)] = expense.Category;

            if (listInfo.SubCategoryColumn is not null)
                excelRowValues[ExcelColumn.DifferenceBetween(listInfo.SubCategoryColumn, firstExcelColumn)] = expense.Subcategory;

            if (listInfo.ShopColumn is not null)
                excelRowValues[ExcelColumn.DifferenceBetween(listInfo.ShopColumn, firstExcelColumn)] = expense.Shop;

            if (listInfo.DescriptionColumn is not null)
                excelRowValues[ExcelColumn.DifferenceBetween(listInfo.DescriptionColumn, firstExcelColumn)] = expense.Description;

            if (listInfo.AmountColumn is not null)
                excelRowValues[ExcelColumn.DifferenceBetween(listInfo.AmountColumn, firstExcelColumn)] =
                    expense.Amount;

            if (listInfo.CurrencyColumn is not null)
                excelRowValues[ExcelColumn.DifferenceBetween(listInfo.CurrencyColumn, firstExcelColumn)] =
                    expense.Currency.ToString();

            while (excelRowValues[^1] == null)
            {
                excelRowValues.RemoveAt(excelRowValues.Count - 1);
            }

            result.Add(excelRowValues);
        }

        return result;
    }
}