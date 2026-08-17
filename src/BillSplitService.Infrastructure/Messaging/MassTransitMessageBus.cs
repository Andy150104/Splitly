using BillSplitService.Application.Abstractions.Services;
using MassTransit;

namespace BillSplitService.Infrastructure.Messaging;

public sealed class MassTransitMessageBus(IPublishEndpoint publishEndpoint) : IMessageBus
{
    public Task PublishAsync<T>(T message, CancellationToken cancellationToken = default) where T : class
    {
        return publishEndpoint.Publish(message, cancellationToken);
    }
}
