using Application.Api;
using Domain;
using Infrastructure.Export;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using TelegramBot.Export;

namespace TelegramBot.Controllers;

[ApiController]
[Route("api/v1")]
public class ExportController(IMediator mediator, IMemoryCache cache, ILogger<ExportController> logger)
    : ControllerBase
{
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(5);
    private const int MaxDays = 366;

    private static string CacheKey(Guid id) => $"export:{id:N}"; // префикс: IMemoryCache общий с другими сервисами

    [HttpPost("export")]
    public async Task<ActionResult<ExportCreatedDto>> Create([FromBody] ExportRequestDto dto, CancellationToken ct)
    {
        if (dto.Format is not ("xlsx" or "pdf")) return BadRequest("Unknown format");
        if (dto.EndDate < dto.StartDate || dto.EndDate.DayNumber - dto.StartDate.DayNumber >= MaxDays)
            return BadRequest("Invalid range");

        logger.LogInformation("Exporting {Format} for {Currency} from {From} to {To}",
            dto.Format, dto.Currency, dto.StartDate, dto.EndDate);

        var data = await mediator.Send(new GetTransactionsApiCommand
        {
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            Currency = Currency.Parse(dto.Currency)
        }, ct);

        var rows = new List<ExportRow>();
        foreach (var (day, dayTransactions) in data.OrderBy(x => x.Key))
        {
            foreach (var income in dayTransactions.Incomes)
            foreach (var position in income.Positions)
            {
                rows.Add(new ExportRow(
                    day,
                    position.Shop?.Name ?? income.Shop.Name,
                    position.Category?.ShortName ?? position.Category?.Name ?? "",
                    position.SubCategory?.ShortName ?? position.SubCategory?.Name,
                    position.Description,
                    position.Amount.Amount));
            }
            
            foreach (var outcome in dayTransactions.Outcomes)
            foreach (var o in outcome.Positions)
            {
                rows.Add(new ExportRow(
                    day,
                    o.Shop?.Name ?? outcome.Shop.Name,
                    o.Category?.ShortName ?? o.Category?.Name ?? "",
                    o.SubCategory?.ShortName ?? o.SubCategory?.Name,
                    o.Description,
                    -o.Amount.Amount));
            }
        }

        if (rows.Count == 0) return new ExportCreatedDto(null, "");

        var fileName = $"transactions_{dto.StartDate:yyyy-MM-dd}_{dto.EndDate:yyyy-MM-dd}.{dto.Format}";
        var file = dto.Format == "pdf"
            ? new StoredExport(ExpensePdf.Build(rows, dto.Currency, dto.StartDate, dto.EndDate), ExpensePdf.ContentType, fileName)
            : new StoredExport(ExpenseXlsx.Build(rows, dto.Currency), ExpenseXlsx.ContentType, fileName);

        var id = Guid.NewGuid();
        cache.Set(CacheKey(id), file, Ttl);

        return new ExportCreatedDto(id, fileName);
    }

    [HttpGet("export/{id:guid}")]
    public IActionResult Download(Guid id)
    {
        if (!cache.TryGetValue(CacheKey(id), out StoredExport? file) || file is null)
            return NotFound();

        return File(file.Content, file.ContentType, file.FileName);
    }
}