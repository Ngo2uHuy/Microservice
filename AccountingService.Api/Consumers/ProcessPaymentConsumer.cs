using System;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using AccountingService.Application.Commands;
using SharedKernel.Events;

namespace AccountingService.Api.Consumers;

public class ProcessPaymentConsumer : IConsumer<ProcessPaymentCommand>
{
    private readonly IMediator _mediator;
    private readonly ILogger<ProcessPaymentConsumer> _logger;

    public ProcessPaymentConsumer(IMediator mediator, ILogger<ProcessPaymentConsumer> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ProcessPaymentCommand> context)
    {
        var message = context.Message;
        _logger.LogInformation("Processing payment for Order: {OrderId}, Amount: {Amount}", message.OrderId, message.Amount);

        try
        {
            if (message.Amount <= 0)
            {
                await context.Publish(new PaymentFailedEvent(message.OrderId, "Invalid payment amount"), context.CancellationToken);
                return;
            }

            // Execute invoice generation from payment event.
            var invoiceId = await _mediator.Send(new GenerateInvoiceCommand
            {
                OrderId = message.OrderId,
                TotalAmount = message.Amount
            }, context.CancellationToken);

            if (invoiceId != Guid.Empty)
            {
                _logger.LogInformation("Payment processed successfully for Order: {OrderId}", message.OrderId);
                await context.Publish(new PaymentProcessedEvent(message.OrderId, invoiceId.ToString()), context.CancellationToken);
            }
            else
            {
                await context.Publish(new PaymentFailedEvent(message.OrderId, "Invoice generation failed"), context.CancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process payment for Order: {OrderId}", message.OrderId);
            await context.Publish(new PaymentFailedEvent(message.OrderId, ex.Message), context.CancellationToken);
        }
    }
}
