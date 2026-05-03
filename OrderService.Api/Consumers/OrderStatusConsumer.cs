using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Logging;
using OrderService.Domain.Entities;
using OrderService.Domain.Repositories;
using SharedKernel;
using SharedKernel.Events;

namespace OrderService.Api.Consumers;

public class OrderStatusConsumer : 
    IConsumer<OrderCompletedEvent>, 
    IConsumer<OrderCancelledEvent>
{
    private readonly IOrderRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<OrderStatusConsumer> _logger;

    public OrderStatusConsumer(IOrderRepository repository, IUnitOfWork unitOfWork, ILogger<OrderStatusConsumer> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<OrderCompletedEvent> context)
    {
        var order = await _repository.GetByIdAsync(context.Message.OrderId, context.CancellationToken);
        if (order != null)
        {
            if (order.Status == OrderStatus.Completed)
            {
                _logger.LogInformation("Order {OrderId} already completed, skip duplicate event.", context.Message.OrderId);
                return;
            }

            if (order.Status == OrderStatus.Cancelled)
            {
                _logger.LogWarning("Order {OrderId} is cancelled, ignoring completed event.", context.Message.OrderId);
                return;
            }

            order.Complete(); // Assuming a Complete method exists to update status
            await _unitOfWork.SaveChangesAsync(context.CancellationToken);
            _logger.LogInformation("Order {OrderId} marked as Completed.", context.Message.OrderId);
        }
    }

    public async Task Consume(ConsumeContext<OrderCancelledEvent> context)
    {
        var order = await _repository.GetByIdAsync(context.Message.OrderId, context.CancellationToken);
        if (order != null)
        {
            if (order.Status == OrderStatus.Cancelled)
            {
                _logger.LogInformation("Order {OrderId} already cancelled, skip duplicate event.", context.Message.OrderId);
                return;
            }

            if (order.Status == OrderStatus.Completed)
            {
                _logger.LogWarning("Order {OrderId} already completed, ignoring cancel event.", context.Message.OrderId);
                return;
            }

            order.Cancel(context.Message.Reason); // Assuming a Cancel method exists
            await _unitOfWork.SaveChangesAsync(context.CancellationToken);
            _logger.LogWarning("Order {OrderId} marked as Cancelled. Reason: {Reason}", context.Message.OrderId, context.Message.Reason);
        }
    }
}
