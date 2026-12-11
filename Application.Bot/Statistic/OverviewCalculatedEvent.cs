using Domain;
using MediatR;

namespace Application.Bot.Statistic;

public class OverviewCalculatedEvent : INotification
{
    public long SessionId { get; init; }
    public Overview Overview { get; init; }
}