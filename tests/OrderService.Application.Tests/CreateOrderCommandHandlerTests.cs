using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using OrderService.Application.Commands.CreateOrder;
using OrderService.Domain.Entities;
using OrderService.Domain.Repositories;
using SharedKernel;
using SharedKernel.Events;
using Microsoft.AspNetCore.Http;
using SharedKernel.Outbox;
using Xunit;

namespace OrderService.Application.Tests;

public class CreateOrderCommandHandlerTests
{
    [Fact]
    public async Task Handle_persists_order_publishes_event_and_returns_id()
    {
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var orderRepository = new Mock<IOrderRepository>();
        orderRepository
            .Setup(r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()))
            .Returns<Order, CancellationToken>((order, _) => Task.FromResult(order));

        OrderCreatedEvent? enqueued = null;
        var outbox = new Mock<IOutboxStore>();
        outbox
            .Setup(o => o.EnqueueAsync(It.IsAny<OrderCreatedEvent>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<OrderCreatedEvent, string?, CancellationToken>((e, _, __) => enqueued = e)
            .Returns(Task.CompletedTask);

        var httpContextAccessor = new Mock<IHttpContextAccessor>();

        var handler = new CreateOrderCommandHandler(
            unitOfWork.Object,
            orderRepository.Object,
            outbox.Object,
            httpContextAccessor.Object);

        var productId = Guid.NewGuid();
        var command = new CreateOrderCommand
        {
            CustomerId = "cust-1",
            Items =
            [
                new OrderItemDto
                {
                    ProductId = productId,
                    ProductName = "Widget",
                    UnitPrice = 10m,
                    Quantity = 2
                }
            ]
        };

        var orderId = await handler.Handle(command, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, orderId);
        orderRepository.Verify(r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
        outbox.Verify(o => o.EnqueueAsync(It.IsAny<OrderCreatedEvent>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);

        Assert.NotNull(enqueued);
        Assert.Equal(orderId, enqueued!.OrderId);
        Assert.Equal("cust-1", enqueued.CustomerId);
        Assert.Single(enqueued.Items);
        Assert.Equal(productId, enqueued.Items[0].ProductId);
        Assert.Equal(2, enqueued.Items[0].Quantity);
    }
}
