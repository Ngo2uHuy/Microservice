# Event Matrix Training

## 1) Muc dich

File nay la bang ma tran event de ban code va verify luong event-driven khong bi dut.
Moi dong trong bang phai map duoc:

- Producer (ai phat)
- Exchange/Queue (RabbitMQ endpoint)
- Consumer (ai nghe)
- Business effect (anh huong nghiep vu)
- Idempotency key
- Retry/DLQ strategy

## 2) Mega flow matrix (chuan de training)

| # | Message | Producer | Queue/Endpoint consume | Consumer | Expected business effect | Idempotency key |
|---|---------|----------|------------------------|----------|--------------------------|-----------------|
| 1 | `OrderCreatedEvent` | `OrderService` OutboxPublisher | `inventory-order-created` | `InventoryService.OrderCreatedConsumer` | Sync inventory snapshot / pre-check (optional) | `EventId` |
| 2 | `OrderCreatedEvent` | `OrderService` OutboxPublisher | auto endpoint from MT | `OrderService.OrderToElasticsearchConsumer` | Index order read model vao Elasticsearch | `EventId` |
| 3 | `OrderCreatedEvent` | `OrderService` OutboxPublisher | saga correlation | `OrderService.OrderStateMachine` | Start saga, state `Pending` | `OrderId` |
| 4 | `ReserveStockCommand` | `OrderService.OrderStateMachine` | `inventory-reserve-stock` | `InventoryService.ReserveStockConsumer` | Tru ton kho neu du hang | `OrderId` |
| 5 | `StockReservedEvent` | `InventoryService.ReserveStockConsumer` | saga correlation | `OrderService.OrderStateMachine` | Chuyen state `StockReserved`, trigger payment | `OrderId` |
| 6 | `StockReservationFailedEvent` | `InventoryService.ReserveStockConsumer` | saga correlation | `OrderService.OrderStateMachine` | Fail saga, phat cancel | `OrderId` |
| 7 | `ProcessPaymentCommand` | `OrderService.OrderStateMachine` | `accounting-process-payment` | `AccountingService.ProcessPaymentConsumer` | Tao invoice + mark payment success/fail | `OrderId` |
| 8 | `PaymentProcessedEvent` | `AccountingService.ProcessPaymentConsumer` | saga correlation | `OrderService.OrderStateMachine` | Chuyen state `Completed`, phat order completed | `OrderId` |
| 9 | `PaymentFailedEvent` | `AccountingService.ProcessPaymentConsumer` | saga correlation | `OrderService.OrderStateMachine` | Fail saga, phat cancel | `OrderId` |
| 10 | `OrderCompletedEvent` | `OrderService.OrderStateMachine` | auto endpoint from MT | `OrderService.OrderStatusConsumer` | Update order status `Completed` | `OrderId` |
| 11 | `OrderCancelledEvent` | `OrderService.OrderStateMachine` | auto endpoint from MT | `OrderService.OrderStatusConsumer` | Update order status `Cancelled` | `OrderId` |
| 12 | `OrderStatusChangedEvent` (new) | `OrderService.OrderStatusConsumer` | `notification-order-status` | `NotificationService.OrderStatusChangedConsumer` | Push realtime den SignalR clients | `EventId` |
| 13 | `ReleaseStockCommand` (new) | `OrderService.OrderStateMachine` khi payment fail | `inventory-release-stock` | `InventoryService.ReleaseStockConsumer` | Compensation: cong lai ton kho | `OrderId` |

## 3) Message schema guideline

Moi message nen co:

- `EventId` (Guid)
- `CorrelationId` (string)
- `OccurredAt` (UTC timestamp)
- `Source` (service name)
- payload business fields

Example shape:

```json
{
  "eventId": "guid",
  "correlationId": "trace-or-request-id",
  "occurredAt": "2026-04-17T10:30:00Z",
  "source": "OrderService",
  "orderId": "guid"
}
```

## 4) Wiring checklist theo service

### OrderService

- Producer:
  - OutboxPublisher publish `OrderCreatedEvent`
  - Saga publish `ReserveStockCommand`, `ProcessPaymentCommand`, `OrderCompletedEvent`, `OrderCancelledEvent`
- Consumer:
  - `OrderStatusConsumer`
  - `OrderToElasticsearchConsumer`
- Must-have:
  - saga correlation by `OrderId`
  - outbox retry and poison handling

### InventoryService

- Consumer:
  - `ReserveStockConsumer`
  - `OrderCreatedConsumer` (neu dung cho snapshot/read projection)
  - `ReleaseStockConsumer` (new)
- Producer:
  - `StockReservedEvent` or `StockReservationFailedEvent`
- Must-have:
  - inbox table or redis dedup for each `EventId`

### AccountingService

- Consumer:
  - `ProcessPaymentConsumer`
- Producer:
  - `PaymentProcessedEvent` / `PaymentFailedEvent`
- Must-have:
  - idempotent by `OrderId`
  - invoice uniqueness by `OrderId`

### NotificationService

- Consumer:
  - `OrderStatusChangedConsumer` (new)
- Producer:
  - SignalR push only (khong can publish bus neu khong co use case)
- Must-have:
  - map user/group routing for targeted push

## 5) Failure scenarios phai pass

- Duplicate `ReserveStockCommand` -> khong tru kho 2 lan.
- Duplicate `ProcessPaymentCommand` -> khong tao 2 invoice.
- RabbitMQ down tam thoi -> outbox retry publish lai.
- Consumer throw exception -> retry -> DLQ neu qua nguong.
- Saga timeout stock/payment -> transition `Failed` + compensation.

## 6) Verify command (manual test script)

1. Login -> lay JWT.
2. Create order with 2 items.
3. Theo doi logs theo `CorrelationId`.
4. Kiem tra:
   - order status progression
   - inventory quantity changed
   - invoice created
   - elastic document indexed
   - signalR event received.
5. Replay same event manually -> verify idempotency.

## 7) Definition of done cho event matrix

- Khong co message "mồ côi" (co producer ma khong consumer, hoac nguoc lai) trong luong chinh.
- Tat ca consumer endpoint deu duoc register trong `Program.cs`.
- Tat ca messages trong matrix deu co test case happy + duplicate.
