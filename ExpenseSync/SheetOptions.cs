using GoogleSheetWriter;

namespace ExpenseSync
{
    public class SheetOptions
    {
        public ListInfo EveryDayExpenses;
        public ListInfo FlatInfo;
        public ListInfo BigDealInfo;
        
        public CurrencyExchangeListInfo CurrencyConversion;
        public FutureExpenseListInfo FutureExpenses;
        
        public ListInfo Incomes;
    }
}