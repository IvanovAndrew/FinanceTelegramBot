using ExpenseSync;
using ExpenseSync.Abstractions;
using ExpenseSync.Domain;
using ExpenseSync.Infrastructure;
using ExpenseSync.Infrastructure.GoogleSpreadsheet;
using ExpenseSync.Infrastructure.Supabase;
using GoogleSheetWriter;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices((context, services) =>
    {
        services.AddLogging();

        string spreadsheetId = Environment.GetEnvironmentVariable("SpreadsheetID") ?? string.Empty;
        string applicationName = Environment.GetEnvironmentVariable("ApplicationName") ?? string.Empty;

        // 1. Google Service
        services.AddScoped<IGoogleService>(sp => 
            new GoogleService(applicationName, spreadsheetId, sp.GetRequiredService<ILogger<GoogleService>>()));

        // 2. Options
        services.AddSingleton(new SheetOptions
        {
            EveryDayExpenses = new ListInfo
            {
                ListName = "Повседневные",
                DateRowResolver = new DateRowResolver(new Dictionary<DateOnly, int>
                {
                    [new DateOnly(2022, 1, 1)] = 1,
                    [new DateOnly(2023, 1, 1)] = 1925, 
                    [new DateOnly(2024, 1, 1)] = 5800,
                    [new DateOnly(2025, 1, 1)] = 11400,
                    [new DateOnly(2025, 2, 1)] = 11750,
                    [new DateOnly(2025, 3, 1)] = 12300,
                    [new DateOnly(2025, 4, 1)] = 13050,
                    [new DateOnly(2025, 5, 1)] = 13675,
                    [new DateOnly(2025, 6, 1)] = 14075,
                    [new DateOnly(2025, 7, 1)] = 14750,
                    [new DateOnly(2025, 8, 1)] = 15100,
                    [new DateOnly(2025, 9, 1)] = 15450,
                    [new DateOnly(2025, 10, 1)] = 16100,
                    [new DateOnly(2025, 11, 1)] = 16450,
                    [new DateOnly(2025, 12, 1)] = 16750,
                    [new DateOnly(2026, 1, 1)] = 17500,
                    [new DateOnly(2026, 2, 1)] = 18200,
                    [new DateOnly(2026, 3, 1)] = 18750,
                    [new DateOnly(2026, 4, 1)] = 19100,
                    [new DateOnly(2026, 5, 1)] = 19700,
                    [new DateOnly(2026, 6, 1)] = 20150,
                    [new DateOnly(2026, 7, 1)] = 20550,
                    [new DateOnly(2026, 8, 1)] = 21100,
                    [new DateOnly(2026, 9, 1)] = 21690,
                    [new DateOnly(2026, 10, 1)] = 22250,
                    [new DateOnly(2026, 11, 1)] = 22900,
                    [new DateOnly(2026, 12, 1)] = 23300,
                }),
                YearColumn = ExcelColumn.FromString("A"),
                MonthColumn = ExcelColumn.FromString("B"),
                DateColumn = ExcelColumn.FromString("C"),
                CategoryColumn = ExcelColumn.FromString("D"),
                SubCategoryColumn = ExcelColumn.FromString("E"),
                ShopColumn = ExcelColumn.FromString("F"),
                DescriptionColumn = ExcelColumn.FromString("G"),
                AmountColumn = ExcelColumn.FromString("H"),
                CurrencyColumn = ExcelColumn.FromString("I"),
            },
            FlatInfo = new ListInfo
            {
                ListName = "Квартира",
                Category = "Квартира",
                YearColumn = ExcelColumn.FromString("A"),
                MonthColumn = ExcelColumn.FromString("B"),
                DateColumn = ExcelColumn.FromString("C"),
                SubCategoryColumn = ExcelColumn.FromString("D"),
                ShopColumn = ExcelColumn.FromString("E"),
                DescriptionColumn = ExcelColumn.FromString("F"),
                AmountColumn = ExcelColumn.FromString("G"),
                CurrencyColumn = ExcelColumn.FromString("H"),
                DateRowResolver = new DateRowResolver(new Dictionary<DateOnly, int>
                {
                    [new DateOnly(2022, 1, 1)] = 2,
                    [new DateOnly(2023, 1, 1)] = 100,
                    [new DateOnly(2024, 1, 1)] = 230,
                    [new DateOnly(2025, 1, 1)] = 390,
                    [new DateOnly(2026, 1, 1)] = 480,
                })
            },
            BigDealInfo = new ListInfo
            {
                ListName = "Крупные",
                Category = "Крупные",
                DateColumn = ExcelColumn.FromString("C"),
                CategoryColumn = ExcelColumn.FromString("D"),
                DescriptionColumn = ExcelColumn.FromString("E"),
                AmountColumn = ExcelColumn.FromString("F"),
                CurrencyColumn = ExcelColumn.FromString("G"),
            },
            CurrencyConversion = new CurrencyExchangeListInfo
            {
                ListName = "Обмен валюты",
                Category = "Обмен валюты",
                DateColumn = ExcelColumn.FromString("C"),
                ShopColumn = ExcelColumn.FromString("D"),
                DescriptionColumn = ExcelColumn.FromString("E"),
                SourceAmountColumn = ExcelColumn.FromString("F"),
                SourceCurrencyColumn = ExcelColumn.FromString("G"),
                TargetAmountColumn = ExcelColumn.FromString("I"),
                TargetCurrencyColumn = ExcelColumn.FromString("J"),
                DateRowResolver = new DateRowResolver(new Dictionary<DateOnly, int>
                {
                    [new DateOnly(2022, 1, 1)] = 2,
                    [new DateOnly(2023, 1, 1)] = 115,
                    [new DateOnly(2024, 1, 1)] = 220,
                    [new DateOnly(2025, 1, 1)] = 300,
                    [new DateOnly(2026, 1, 1)] = 410,
                }),
            },
            Incomes = new ListInfo
            {
                IsIncome = true,
                ListName = "Доходы",
                YearColumn = ExcelColumn.FromString("A"),
                MonthColumn = ExcelColumn.FromString("B"),
                DateColumn = ExcelColumn.FromString("C"),
                CategoryColumn = ExcelColumn.FromString("D"),
                ShopColumn = ExcelColumn.FromString("E"),
                DescriptionColumn = ExcelColumn.FromString("F"),
                AmountColumn = ExcelColumn.FromString("G"),
                CurrencyColumn = ExcelColumn.FromString("H"),
            },
            FutureExpenses = new FutureExpenseListInfo
            {
                ListName = "Обязательные траты",
                NameColumn = ExcelColumn.FromString("A"),
                CategoryColumn = ExcelColumn.FromString("B"),
                SubCategoryColumn = ExcelColumn.FromString("C"),
                ShopColumn = ExcelColumn.FromString("D"),
                FrequencyColumn = ExcelColumn.FromString("E"),
                DayColumn = ExcelColumn.FromString("F"),
                WayColumn = ExcelColumn.FromString("G"),
                SumColumn = ExcelColumn.FromString("H"),
                CurrencyColumn = ExcelColumn.FromString("I"),
                IsActualColumn = ExcelColumn.FromString("J"),
            }
        });

        services.AddSingleton(new CategoryToListMappingOptions
        {
            DefaultCategory = "Повседневные",
            CategoryToList = new Dictionary<string, string>
            {
                ["Квартира"] = "Квартира",
                ["Обмен валюты"] = "Обмен валюты",
                ["Операция"] = "Крупные",
            }
        });

        services.AddSingleton(sp =>
        {
            var url = Environment.GetEnvironmentVariable("SUPABASE_URL") 
                ?? throw new InvalidOperationException("SUPABASE_URL is missing");
            var key = Environment.GetEnvironmentVariable("SUPABASE_KEY") 
                ?? throw new InvalidOperationException("SUPABASE_KEY is missing");

            return new Supabase.Client(url, key, new Supabase.SupabaseOptions { Schema = "finance" });
        });

        services.AddKeyedScoped<IMoneyTransferRepository, ExpenseSheetRepository>("sheet");       
        services.AddKeyedScoped<IMoneyTransferRepository, IncomeSheetRepository>("sheet-income");
        services.AddKeyedScoped<IMoneyTransferRepository, SupabaseRepository>("supabase");
 
        services.AddScoped<ExpenseSyncService>(sp =>
        {
            var sources = new List<IMoneyTransferRepository>
            {
                sp.GetRequiredKeyedService<IMoneyTransferRepository>("sheet"),
                sp.GetRequiredKeyedService<IMoneyTransferRepository>("sheet-income")
            };
            var destination = sp.GetRequiredKeyedService<IMoneyTransferRepository>("supabase");
            var logger = sp.GetRequiredService<ILogger<ExpenseSyncService>>();
            return new ExpenseSyncService(sources, destination, logger);
        });

        services.AddScoped<ISheetRepository<CurrencyExchange>, CurrencyExchangeFromSheetRepository>();
        services.AddScoped<IFutureExpenseRepository, FutureExpenseRepository>();
    })
    .Build();

host.Run();