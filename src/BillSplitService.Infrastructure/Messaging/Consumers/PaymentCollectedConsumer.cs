using BillSplitService.Application.Events;
using MassTransit;

namespace BillSplitService.Infrastructure.Messaging.Consumers;

// Legacy collection messages must never authorize a transfer.
public sealed class PaymentCollectedConsumer : IConsumer<PaymentCollectedEvent>
{
    public Task Consume(ConsumeContext<PaymentCollectedEvent> context) => Task.CompletedTask;
}
