using Application.Contracts.FNS;
using Domain;

namespace Infrastructure.Fns;

public interface IFnsShopNameResolver
{
    Shop? Resolve(FnsCheckInfo checkInfo);
}

public class FnsShopNameResolver : IFnsShopNameResolver
{
    private static Dictionary<string, string> _shopNameReplacements = new Dictionary<string, string>
    {
        { "ПАО", string.Empty },
        { "ООО", string.Empty },
        { "ОБЩЕСТВО С ОГРАНИЧЕННОЙ ОТВЕТСТВЕННОСТЬЮ", string.Empty },
        { "Общество с ограниченной ответственностью", string.Empty },
        { "АКЦИОНЕРНОЕ ОБЩЕСТВО", string.Empty },
        { "\"ТОРГОВЫЙ ДОМ \"", string.Empty },
        {"Агроторг", "Пятёрочка"},
        {"БЭСТ ПРАЙС", "Fix Price"},
        {"Интернет Решения", "Озон"},
        {"ИНТЕРНЕТ РЕШЕНИЯ", "Озон"},
        {"РВБ", "Wildberries"},
        {"ТК Прогресс", "Семишагофф"},
        {"ПЕРЕКРЕСТОК", "Перекрёсток"},
    };

    public Shop? Resolve(FnsCheckInfo checkInfo)
    {
        if (IsIndividualEntrepreneur(checkInfo.User))
        {
            return Shop.Create(CleanName(checkInfo.RetailPlace));
        }
        
        string mainString = checkInfo.User;
        
        foreach (KeyValuePair<string, string> nameReplacement in _shopNameReplacements)
        {
            if (checkInfo.RetailPlace.Contains(nameReplacement.Key, StringComparison.InvariantCultureIgnoreCase))
            {
                mainString = checkInfo.RetailPlace;
                break;
            }
        }        

        return Shop.Create(CleanName(mainString));
    }
    
    private bool IsIndividualEntrepreneur(string s)
    {
        if (string.IsNullOrEmpty(s)) return false;

        if (s.Contains("ИП", StringComparison.InvariantCultureIgnoreCase) ||
            s.Contains("индивидуальный предприниматель", StringComparison.InvariantCultureIgnoreCase))
        {
            return true;
        }
        
        // if it contains a name in the format "Lastname Firstname Patronymic" or "Firstname Lastname", we can assume it's an individual entrepreneur
        var nameParts = s.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (nameParts.Length == 3)
        {
            var patronymic = nameParts[2];
            if (patronymic.EndsWith("вич", StringComparison.InvariantCultureIgnoreCase) || 
                patronymic.EndsWith("вна", StringComparison.InvariantCultureIgnoreCase) ||
                patronymic.Equals("Ильич", StringComparison.InvariantCultureIgnoreCase) ||
                patronymic.Equals("Ильинична", StringComparison.InvariantCultureIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private string? CleanName(string s)
    {
        if (string.IsNullOrEmpty(s)) return null;

        string shopName = s;
        foreach (var (key, value) in _shopNameReplacements)
        {
            shopName = shopName.Replace(key, value).Trim().Trim('\"');
        }

        return shopName.Trim().Trim('\"');
    }
}