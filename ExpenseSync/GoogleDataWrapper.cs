using System.Globalization;
using System.Runtime.CompilerServices;
using ExpenseSync.Domain;
using ExpenseSync.Infrastructure.GoogleSpreadsheet;
using GoogleSheetWriter;

[assembly: InternalsVisibleTo("ExpenseSync.Test")]

namespace ExpenseSync
{
    internal class GoogleDataWrapper
    {
        private readonly IReadOnlyDictionary<ExcelColumn, CellData> _cellData;
        private readonly ListInfo _columnNames;
        private readonly CultureInfo _culture;

        internal GoogleDataWrapper(IReadOnlyDictionary<ExcelColumn, CellData> cellData, ListInfo columnNames, CultureInfo culture)
        {
            _cellData = cellData;
            _culture = culture;
            _columnNames = columnNames;
        }

        public DateOnly Date => DateOnly.TryParse(GetByColumnName(_columnNames.DateColumn), _culture, DateTimeStyles.None, out var date)? date : DateOnly.MinValue;

        public string Category =>
            _columnNames.Category?? GetByColumnName(_columnNames.CategoryColumn)?? "UNKNOWN";

        public string? SubCategory => GetByColumnName(_columnNames.SubCategoryColumn);
        public string? Shop => GetByColumnName(_columnNames.ShopColumn);
        public string? Description => GetByColumnName(_columnNames.DescriptionColumn);

        public decimal Amount => ParseAmount(GetByColumnName(_columnNames.AmountColumn));

        public string Currency => GetByColumnName(_columnNames.CurrencyColumn); 

        private string? GetByColumnName(ExcelColumn? excelColumn)
        {
            if (excelColumn == null || !_cellData.TryGetValue(excelColumn, out var value) || !value.Filled) return null;

            return value.Value;
        }

        private decimal ParseAmount(params string[] values)
        {
            foreach (var s in values)
            {
                var trimmedValue = Normalize(s);
                if (decimal.TryParse(trimmedValue, NumberStyles.Currency, _culture, out var value))
                {
                    return value;
                }
            }

            return 0;
        }
        
        private string Normalize(string? input) => (input ?? string.Empty).Trim();
    }
}