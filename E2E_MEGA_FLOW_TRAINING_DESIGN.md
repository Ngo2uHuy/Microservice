# E2E Mega Flow Training Design

## 1) Muc tieu huan luyen

Thiet ke nay mo ta **mot luong end-to-end lon nhat** de ban code theo va hoc duoc nhieu ky thuat nhat trong he thong hien tai:

- API Gateway + JWT + RBAC
- Clean Architecture (Api -> Application -> Domain -> Infrastructure)
- CQRS + MediatR
- Event-Driven + Saga Orchestration
- Outbox + Inbox/Idempotency
- PostgreSQL + Redis + Elasticsearch
- Notification real-time qua SignalR
- Telemetry/Tracing + Correlation ID
- Retry, redelivery, DLQ, compensating action
- Partition DB cho bang lon

## 2) User Story (business flow)

Nguoi dung dat don hang co thanh toan online:

1. User dang nhap qua `AuthService` va nhan access token + refresh token.
2. Frontend gui `POST /api/orders` qua `ApiGateway`.
3. `OrderService` tao order, ghi outbox `OrderCreatedEvent` cung transaction.
4. Outbox publisher phat `OrderCreatedEvent` len RabbitMQ.
5. Saga state machine cua `OrderService` nghe event, ra lenh `ReserveStockCommand`.
6. `InventoryService` tru ton kho:
   - Thanh cong -> phat `StockReservedEvent`
   - That bai -> phat `StockReservationFailedEvent`
7. Saga nhan ket qua:
   - Thanh cong -> phat `ProcessPaymentCommand`
   - That bai -> phat `OrderCancelledEvent` (compensation)
8. `AccountingService` xu ly payment + tao invoice:
   - Thanh cong -> `PaymentProcessedEvent`
   - That bai -> `PaymentFailedEvent`
9. Saga nhan ket qua payment:
   - Thanh cong -> `OrderCompletedEvent`
   - That bai -> `OrderCancelledEvent`
10. `OrderService` consumer cap nhat trang thai order.
11. `NotificationService` gui realtime thong bao cho user qua SignalR.
12. Read model:
   - Elasticsearch de query order nhanh
   - API tra ve timeline xu ly order.

## 3) Boundaries va trach nhiem service

- `ApiGateway`: route, auth middleware, rate limit, correlation ID, health UI.
- `AuthService`: login/refresh/revoke/register, JWT issue/validate.
- `OrderService`: aggregate order, saga orchestration, outbox, query API.
- `InventoryService`: reserve/release stock, idempotent consumer.
- `AccountingService`: process payment, issue invoice, recurring reconciliation.
- `NotificationService`: push event den client (SignalR).
- `SharedKernel`: event contracts, response wrapper, middleware chung.

## 4) Event contracts (de training)

Dung contracts tai `SharedKernel/Events` va bo sung neu can:

- `OrderCreatedEvent`
- `ReserveStockCommand`
- `StockReservedEvent`
- `StockReservationFailedEvent`
- `ProcessPaymentCommand`
- `PaymentProcessedEvent`
- `PaymentFailedEvent`
- `OrderCompletedEvent`
- `OrderCancelledEvent`
- (Moi) `OrderStatusChangedEvent` de thong bao cho NotificationService

Rule training:

- Moi event phai co `EventId`, `OccurredAt`, `CorrelationId`, `Source`.
- Consumer bat buoc idempotent theo `EventId`.

## 5) Trinh tu xu ly (sequence de code)

### Phase A - Auth + Gateway baseline

1. Hoan thien JWT config o tat ca services.
2. Gateway route full:
   - `/api/auth/*`
   - `/api/orders/*`
   - `/api/inventory/*`
   - `/api/invoices/*`
   - `/api/notification/*`
   - `/hub/notifications/*`
3. Them policy:
   - User: tao order
   - Admin: xem reconciliation/hangfire

### Phase B - Write side order

1. `CreateOrderCommand` validate input.
2. Tao aggregate `Order` + `OrderItems`.
3. Save DB + write Outbox trong cung UoW.
4. Outbox publisher publish event va retry bounded.

### Phase C - Saga orchestration

1. Saga states:
   - `Pending`
   - `StockReserved`
   - `PaymentProcessed`
   - `Completed`
   - `Failed`
2. Transition + timeout:
   - Neu stock khong phan hoi sau N giay -> fail + cancel.
   - Neu payment timeout -> fail + cancel.
3. Emit domain/integration status events moi transition.

### Phase D - Inventory + Accounting consumers

1. Inventory reserve/release stock + Redis cache sync.
2. Accounting process payment (fake gateway or sandbox) + create invoice.
3. Ca 2 service deu:
   - idempotent inbox
   - retry + dead-letter aware
   - log correlation.

### Phase E - Read side + Notification

1. `OrderToElasticsearchConsumer` index document read model.
2. Query APIs:
   - list orders
   - get by id
   - get processing timeline
3. Notification service subscribe `OrderStatusChangedEvent` va push SignalR.

### Phase F - Operability

1. OpenTelemetry traces xuyen suot (gateway -> all services).
2. Health checks + readiness/liveness.
3. Dashboards:
   - Order throughput
   - Failed events
   - DLQ size
4. Runbook su co:
   - broker down
   - db slow
   - duplicate event storm.

## 6) Data model de huan luyen

### Order DB

- `Orders`
- `OrderItems`
- `order_outbox`
- `order_saga_state`
- (Moi) `order_inbox` (optional if service consumes external events)

### Inventory DB

- `InventoryItems`
- (Moi) `inventory_inbox`

### Accounting DB

- `Invoices`
- (Moi) `accounting_inbox`

## 7) Partition strategy (production-like training)

Muc tieu: hoc cach scale data lon va maintenance.

- Partition theo thang cho:
  - `Orders` (by `CreatedAt`)
  - `Invoices` (by `CreatedAt`)
  - `order_outbox` (by `OccurredAt`)
- Startup initializer:
  - tao partition thang hien tai + thang tiep theo
  - khong crash neu parent table chua partitioned.
- Job dinh ky:
  - tao partition truoc 2-3 thang
  - archive partition cu.

## 8) Reliability patterns can bat buoc

- Outbox pattern cho publisher.
- Inbox (dedup) cho consumers.
- Retry + delayed redelivery.
- Circuit breaker cho external payment call.
- Compensating action:
  - stock reserved but payment fail -> release stock.
- Exactly-once business effect (khong can exactly-once transport).

## 9) Security checklist

- JWT key khong hardcode, lay tu env/secret store.
- TLS internal (neu deploy k8s/prod).
- Role-based authorization tren endpoint nhay cam.
- Audit log:
  - login fail
  - payment fail
  - manual compensation.

## 10) Test strategy (hoc bai ban)

### Unit tests

- Aggregate rules (`Order`, `Invoice`, inventory deduction).
- Command handlers.
- Saga transition logic.

### Integration tests

- API -> DB write success.
- Outbox publisher publish dung event.
- Consumer idempotency (deliver same event 2 lan).

### E2E tests

- Happy path: order complete.
- Stock fail path: order cancelled.
- Payment fail path: order cancelled + stock release.
- Broker transient down path: recover and continue.

## 11) Acceptance criteria cho dong code training

- Co trace id xuyen suot mot order.
- Khong mat event khi RabbitMQ tam down.
- Khong process duplicate business effect khi event duplicate.
- Thoi gian query order by id tu read model < 200ms (local target).
- Dashboard co the chi ra order dang kẹt o state nao.

## 12) Backlog implementation de ban code theo thu tu

1. Chuan hoa contracts (`EventId`, `OccurredAt`, `CorrelationId`).
2. Them inbox tables + dedup middleware cho consumers.
3. Hoan thien saga timeout + compensation release stock.
4. Tao `OrderStatusChangedEvent` + Notification consumer.
5. Bo sung query timeline order.
6. Hoan thien partition migration parent tables.
7. Viet test E2E 3 nhanh (happy, stock fail, payment fail).
8. Bo sung runbook + metrics dashboard.

## 13) "Definition of Done" cho bai training

- Demo live:
  - tao order -> thay status realtime tren frontend.
  - co invoice khi payment success.
  - fail flow van an toan du lieu.
- Co tai lieu:
  - architecture diagram
  - event matrix producer/consumer
  - troubleshooting guide.
- Co test automation chay pass.

---

Neu ban muon, buoc tiep theo minh co the tao them:

- `EVENT_MATRIX_TRAINING.md` (bang producer-consumer chi tiet)
- `PHASE_CHECKLIST.md` (checkbox theo tung phase de code va danh dau)
- `LOCAL_E2E_RUNBOOK.md` (lenh chay local theo thu tu service)
