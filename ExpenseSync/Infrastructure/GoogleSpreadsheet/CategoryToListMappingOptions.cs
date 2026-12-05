namespace ExpenseSync.Infrastructure.GoogleSpreadsheet
{
    public class CategoryToListMappingOptions
    {
        public string DefaultCategory;
        public Dictionary<string, string> CategoryToList;
        public CategoryToListMappingOptions()
        {
        }
    }
}