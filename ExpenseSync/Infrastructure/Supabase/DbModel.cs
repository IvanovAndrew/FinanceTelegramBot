using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace ExpenseSync.Infrastructure.Supabase;

[Table("moneytransfer")]
public class MoneyTransferDb : BaseModel
{
    [PrimaryKey("id", false)]
    public int Id { get; set; }

    [Column("date")]
    public DateOnly Date { get; set; }
    
    [Column("category_id")]
    public int CategoryId { get; set; }
    
    [Column("subcategory_id")]
    public int? SubCategoryId { get; set; }
    
    [Column("shop")]
    public string? Shop { get; set; }
    
    [Column("description")]
    public string? Description { get; set; }
    
    [Column("amount")]
    public decimal Amount { get; set; }
    
    [Column("currency_id")]
    public int CurrencyId { get; set; }
}

[Table("category")]
public class CategoryDb : BaseModel
{
    [PrimaryKey("id")]
    public int Id { get; set; }

    [Column("code")]
    public string Code { get; set; } = default!;

    [Column("name")]
    public string Name { get; set; } = default!;

    [Column("is_income")]
    public bool IsIncome { get; set; }
}

[Table("subcategory")]
public class SubcategoryDb : BaseModel
{
    [PrimaryKey("id")]
    public int Id { get; set; }

    [Column("category_id")]
    public int CategoryId { get; set; }

    [Column("code")]
    public string Code { get; set; } = default!;

    [Column("name")]
    public string Name { get; set; } = default!;
}

[Table("currency")]
public class CurrencyDb : BaseModel
{
    [PrimaryKey("id", false)]
    public int Id { get; set; }

    [Column("name")]
    public string Name { get; set; } = default!;
}