# Microservice Detailed Design

Tai lieu nay di sau vao tung service de ban map "yeu cau -> code -> data -> event".

## 1) Auth Service

### Responsibility

- Xac thuc user.
- Phat hanh JWT.
- Quan ly refresh token (neu bat).

### API chinh

- `POST /api/auth/login`

### Data model chinh

- `AuthUser`
- `RefreshToken` (neu co)

### Notes

- JWT config phai dong bo `Key/Issuer/Audience` voi Gateway va cac service downstream.
- Khong hard-code secret trong code.

## 2) Order Service

### Responsibility

- Nhan yeu cau tao don.
- Luu order write model vao PostgreSQL.
- Ghi outbox event atomically.
- Dieu phoi saga xu ly reserve stock + payment.

### Pattern dang dung

- CQRS + MediatR cho command handling.
- Outbox pattern (`order_outbox`).
- Saga State Machine (`order_saga_state`).

### Luong tao don

1. `CreateOrderCommandHandler` tao aggregate `Order`.
2. Save DB qua `IOrderRepository + IUnitOfWork`.
3. Ghi `OrderCreatedEvent` vao outbox.
4. Background `OutboxPublisherService` publish event.

### Consumer trong Order

- `OrderToElasticsearchConsumer`: cap nhat read model.
- `OrderStatusConsumer`: cap nhat status cuoi cung `Completed/Cancelled`.

### Critical constraints

- Khong publish event truc tiep trong transaction write.
- Must idempotent khi consume events do broker redelivery.

## 3) Inventory Service

### Responsibility

- Quan ly ton kho.
- Nhan command reserve stock.
- Phan hoi reserve result cho saga.

### Consumers

- `ReserveStockConsumer`:
  - validate input
  - check ton kho
  - tru kho va save
  - publish `StockReservedEvent` hoac `StockReservationFailedEvent`
- `OrderCreatedConsumer`:
  - muc dich projection/inbox idempotency

### Data

- `InventoryItems` table
- Redis cache key theo product

### Critical constraints

- Reserve phai atomic theo don.
- Retry khong duoc tru kho trung.

## 4) Accounting Service

### Responsibility

- Nhan command xu ly payment.
- Tao invoice.
- Publish payment result.

### Consumer

- `ProcessPaymentConsumer`
  - validate amount
  - `GenerateInvoiceCommand`
  - publish `PaymentProcessedEvent` hoac `PaymentFailedEvent`

### Data

- Invoice table
- Hangfire jobs (reconciliation)

### Critical constraints

- Invoice can unique theo `OrderId`.
- Duplicate command khong tao duplicate invoice.

## 5) Notification Service

### Responsibility

- Push thong bao real-time (SignalR).
- Co the subscribe status changed event.

### Endpoint real-time

- `/hub/notifications`

## 6) API Gateway

### Responsibility

- Entry point duy nhat cho frontend.
- Reverse proxy route theo prefix.
- Auth middleware.
- Health UI.

### Config chinh

- Route/cluster trong `ApiGateway/appsettings.json`.
- HealthChecksUI endpoints qua config.

## 7) SharedKernel

### Vai tro

- Utility va abstraction dung chung:
  - `IUnitOfWork`
  - Health extension
  - Logging setup
  - Resilience policies
  - Event contracts

### Rule

- Chi chua "cross-cutting concerns".
- Khong nhung business logic cua 1 domain cu the vao day.

## 8) Event/Command contracts can nho

- `OrderCreatedEvent`
- `ReserveStockCommand`
- `StockReservedEvent`
- `StockReservationFailedEvent`
- `ProcessPaymentCommand`
- `PaymentProcessedEvent`
- `PaymentFailedEvent`
- `OrderCompletedEvent`
- `OrderCancelledEvent`

## 9) Sequence map nhanh

1. FE tao order -> Gateway -> Order API
2. Order DB + Outbox
3. Outbox publish `OrderCreatedEvent`
4. Saga reserve stock
5. Inventory phan hoi
6. Saga process payment
7. Accounting phan hoi
8. Saga finalize + Order status update
9. Notification push

## 10) Runtime checklist cho moi service

- Co health endpoint `/health`
- Co retry/redelivery policy phu hop
- Co idempotency strategy
- Co migration/startup DB strategy
- Co structured logging + correlation id

