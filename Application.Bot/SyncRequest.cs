using Application.Core;
using Application.Core.Services;
using Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Bot;

public record SyncRequest : IRequest
{
    public long SessionId { get; init; }
    public string SyncRange { get; init; }
}

public class SyncRequestHandler(IMoneyTransferSync sync, IDateTimeService dateTimeService, IConversation conversation, ILogger<SyncRequestHandler> logger) : IRequestHandler<SyncRequest>
{
    public async Task Handle(SyncRequest request, CancellationToken cancellationToken)
    {
        logger.LogInformation($"Sync request {request} received");

        var parts = request.SyncRange
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(r => r.Trim())
            .ToArray();

        if (!TryResolveSync(parts, cancellationToken, out var syncTask, out var description, out var error))
        {
            await conversation.Update(request.SessionId, Screens.Notify(error!), cancellationToken);
            return;
        }

        logger.LogInformation($"Sync resolved as: {description}");

        var result = await syncTask!;

        var message = result.IsSuccess
            ? $"Synchronized period: {description}"
            : result.Error;

        await conversation.Update(request.SessionId, Screens.Notify(message), cancellationToken);
    }

    private bool TryResolveSync(
        string[] parts,
        CancellationToken cancellationToken,
        out Task<Result<bool>>? syncTask,
        out string? description,
        out string? error)
    {
        syncTask = null;
        description = null;
        error = null;

        switch (parts.Length)
        {
            case 0:
                error = "Sync range missed";
                return false;
            
            case 1 when dateTimeService.TryParseMonth(parts[0], out var month):
                syncTask = sync.Sync(month, cancellationToken);
                description = month.ToString(DateFormat.FullMonthName);
                return true;

            case 1 when dateTimeService.TryParseDate(parts[0], out var date):
                syncTask = sync.Sync(date, cancellationToken);
                description = date.ToString(DateFormat.Day);
                return true;

            case 1:
                error = $"Couldn't parse the period: {parts[0]}";
                return false;

            case 2:
                if (!dateTimeService.TryParseDate(parts[0], out var from))
                {
                    error = $"Couldn't parse the period start: {parts[0]}";
                    return false;
                }

                if (!dateTimeService.TryParseDate(parts[1], out var to))
                {
                    error = $"Couldn't parse the period end: {parts[1]}";
                    return false;
                }

                syncTask = sync.Sync(from, to, cancellationToken);
                description = $"from {from.ToString(DateFormat.Day)} to {to.ToString(DateFormat.Day)}";
                return true;

            default:
                error = $"Too many arguments: {string.Join(' ', parts)}";
                return false;
        }
    }
}