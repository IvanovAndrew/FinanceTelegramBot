using System.Text.Json.Serialization;
using Refit;

namespace Infrastructure.ExpenseSync;

public record SyncRequestDto(DateOnly From, DateOnly To);

public sealed record ApiErrorResponse
{
    [JsonPropertyName("message")]
    public string? Message { get; init; }

    [JsonPropertyName("traceId")]
    public string? TraceId { get; init; }
}

public interface IMoneyTransferSyncApi
{
    [Post("/Sync")]
    Task Sync([Body] SyncRequestDto request, CancellationToken cancellationToken);
}