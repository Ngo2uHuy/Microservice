using System;
using System.Collections.Generic;

namespace SharedKernel.Events;

public record ReserveStockCommand(Guid OrderId, List<OrderItemMessage> Items);
public record StockReservedEvent(Guid OrderId);

public record StockReservationFailedEvent(Guid OrderId, string Reason);

public record ProcessPaymentCommand(Guid OrderId, decimal Amount);

public record PaymentProcessedEvent(Guid OrderId, string InvoiceId);

public record PaymentFailedEvent(Guid OrderId, string Reason);

public record OrderCompletedEvent(Guid OrderId);

public record OrderCancelledEvent(Guid OrderId, string Reason);
