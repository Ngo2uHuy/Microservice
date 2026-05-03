using System;
using MassTransit;
using SharedKernel.Events;

namespace OrderService.Application.Sagas;

public class OrderStateMachine : MassTransitStateMachine<OrderState>
{
    // States
    public State Pending { get; private set; } = null!;
    public State StockReserved { get; private set; } = null!;
    public State Completed { get; private set; } = null!;
    public State Failed { get; private set; } = null!;

    // Events
    public Event<OrderCreatedEvent> OrderCreated { get; private set; } = null!;
    public Event<StockReservedEvent> StockReservedSuccess { get; private set; } = null!;
    public Event<StockReservationFailedEvent> StockReservedFailed { get; private set; } = null!;
    public Event<PaymentProcessedEvent> PaymentProcessed { get; private set; } = null!;
    public Event<PaymentFailedEvent> PaymentFailed { get; private set; } = null!;

    public OrderStateMachine()
    {
        InstanceState(x => x.CurrentState);

        Event(() => OrderCreated, x => x.CorrelateById(m => m.Message.OrderId));
        Event(() => StockReservedSuccess, x => x.CorrelateById(m => m.Message.OrderId));
        Event(() => StockReservedFailed, x => x.CorrelateById(m => m.Message.OrderId));
        Event(() => PaymentProcessed, x => x.CorrelateById(m => m.Message.OrderId));
        Event(() => PaymentFailed, x => x.CorrelateById(m => m.Message.OrderId));

        Initially(
            When(OrderCreated)
                .Then(context =>
                {
                    context.Saga.OrderId = context.Message.OrderId;
                    context.Saga.TotalAmount = context.Message.TotalAmount;
                    context.Saga.CreatedAt = DateTime.UtcNow;
                    context.Saga.UpdatedAt = DateTime.UtcNow;
                })
                .Publish(context => new ReserveStockCommand(context.Message.OrderId, context.Message.Items))
                .TransitionTo(Pending));

        During(Pending,
            When(StockReservedSuccess)
                .Then(context => context.Saga.UpdatedAt = DateTime.UtcNow)
                .Publish(context => new ProcessPaymentCommand(context.Saga.OrderId, context.Saga.TotalAmount))
                .TransitionTo(StockReserved),
            When(StockReservedFailed)
                .Then(context => context.Saga.UpdatedAt = DateTime.UtcNow)
                .Publish(context => new OrderCancelledEvent(context.Saga.OrderId, context.Message.Reason))
                .TransitionTo(Failed)
                .Finalize());

        During(StockReserved,
            When(PaymentProcessed)
                .Then(context => context.Saga.UpdatedAt = DateTime.UtcNow)
                .Publish(context => new OrderCompletedEvent(context.Saga.OrderId))
                .TransitionTo(Completed)
                .Finalize(),
            When(PaymentFailed)
                .Then(context => context.Saga.UpdatedAt = DateTime.UtcNow)
                .Publish(context => new OrderCancelledEvent(context.Saga.OrderId, context.Message.Reason))
                .TransitionTo(Failed)
                .Finalize());

        SetCompletedWhenFinalized();
    }
}
