using Application.Bot;
using Application.Bot.Statistic;
using Application.Core;
using Application.Core.Services;
using Azure.Monitor.OpenTelemetry.Exporter;
using Domain;
using Domain.Services;
using Infrastructure;
using Infrastructure.GoogleSpreadsheet;
using Infrastructure.Telegram;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Polly;
using Refit;
using Telegram.Bot;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING")))
{
    builder.Services.AddOpenTelemetry()
        .UseFunctionsWorkerDefaults()
        .UseAzureMonitorExporter();
}

builder.Services.AddLogging();

var adminIds = ParseIdsFromEnv("ADMIN_USER_IDS");

builder.Services.AddSingleton(new UserSettings
{
    Authenticated = adminIds,
    Admins = adminIds
});

builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(typeof(GetStatisticMonthRequestCommandHandler).Assembly));

builder.Services.AddRefitClient<IGoogleSpreadsheetApi>()
    .ConfigureHttpClient(c =>
    {
        c.BaseAddress = new Uri(Environment.GetEnvironmentVariable("GOOGLESPREADSHEET_URL"));
        c.Timeout = TimeSpan.FromMinutes(2);
    })
    .AddHttpMessageHandler<RefitMessageHandler>()
    .AddTransientHttpErrorPolicy(policy => policy
        .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromMilliseconds(200 * Math.Pow(2, retryAttempt))))
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
        PooledConnectionIdleTimeout = TimeSpan.FromMinutes(1)
    });

builder.Services.AddTransient<RefitMessageHandler>();

builder.Services.AddSingleton<IGoogleSpreadsheetService, GoogleSpreadsheetService>();

builder.Services.AddSingleton<IUserRepository, UserRepository>();
builder.Services.AddSingleton<IAuthenticationService, AuthenticationService>();

builder.Services.AddSingleton<ICurrencyExchangeOutcomeMatcher, CurrencyExchangeOutcomeMatcher>();

// Register the core service
builder.Services.AddSingleton<FinanceRepository>();

// Register the decorator by specifying it to use the core service as a dependency
builder.Services.AddSingleton<IFinanceRepository>(provider =>
{
    var coreService = provider.GetRequiredService<FinanceRepository>();
    var logger = provider.GetRequiredService<ILogger<FinanceRepositoryDecorator>>();
    return new FinanceRepositoryDecorator(coreService, logger);
});

builder.Services.AddSingleton<IExpensesService, ExpensesService>();

var telegramToken = Environment.GetEnvironmentVariable("TELEGRAM_TOKEN");
builder.Services.AddHttpClient("telegram_bot")
    .AddTypedClient<ITelegramBotClient>((httpClient) => 
        new TelegramBotClient(telegramToken, httpClient));

builder.Services.AddSingleton<IPictureGenerator, ScottPlotPictureGenerator>();
builder.Services.AddSingleton<IMessageService, TelegramMessageService>();
builder.Services.AddSingleton<IConversation, TelegramConversation>();
builder.Services.AddSingleton<IConversationStateStore, ConversationStateStore>();

builder.Build().Run();

static List<long> ParseIdsFromEnv(string variableName) =>
    (Environment.GetEnvironmentVariable(variableName) ?? "")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    .Select(long.Parse)
    .ToList();