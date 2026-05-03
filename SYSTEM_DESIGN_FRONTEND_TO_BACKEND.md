# System Design Frontend to Backend

Tai lieu nay mo ta luong end-to-end cua du an ERP microservices theo cach "nhin tong the truoc, code sau".

## 1) Muc tieu kien truc

- Tach rieng domain thanh cac service: `Auth`, `Order`, `Inventory`, `Accounting`, `Notification`.
- Dung `ApiGateway` lam single entry point cho frontend.
- Dung message bus (`RabbitMQ`) de xu ly nghiep vu lien service theo kieu bat dong bo.
- Dam bao quan sat duoc he thong qua logs, health checks, metrics.

## 2) Toan canh thanh phan

- Frontend: `Frontend` (Vue 3 + Vite + Pinia + Router + Axios)
- Edge/API: `ApiGateway` (YARP reverse proxy)
- Domain services:
  - `AuthService.Api`: xac thuc JWT
  - `OrderService.Api`: tao don hang, saga orchestration, outbox publisher
  - `InventoryService.Api`: tru kho, phan hoi reserve success/fail
  - `AccountingService.Api`: xu ly thanh toan/tao invoice
  - `NotificationService.Api`: SignalR thong bao real-time
- Shared libs: `SharedKernel` (health, logging, resilience, contracts dung chung)
- Infra:
  - PostgreSQL: du lieu giao dich
  - Redis: cache/idempotency inbox key
  - RabbitMQ: event/command bus
  - Elasticsearch: read model cho query order

## 3) Luong request dong bo (synchronous)

### 3.1 Dang nhap

1. Frontend goi `POST /api/auth/login` (qua gateway).
2. Gateway route sang Auth service.
3. Auth tra JWT.
4. Frontend luu JWT va gui trong header `Authorization: Bearer <token>`.

### 3.2 Tao don hang

1. Frontend goi `POST /api/orders`.
2. Gateway route sang Order service.
3. Order service validate + save order vao DB.
4. Order service ghi `OrderCreatedEvent` vao outbox cung transaction.

## 4) Luong su kien bat dong bo (asynchronous)

1. `OutboxPublisherService` lay event tu bang outbox va publish len RabbitMQ.
2. `OrderStateMachine` nhan `OrderCreatedEvent` va publish `ReserveStockCommand`.
3. Inventory nhan command:
   - Neu du ton kho -> publish `StockReservedEvent`
   - Neu khong du -> publish `StockReservationFailedEvent`
4. Saga nhan ket qua:
   - Stock ok -> publish `ProcessPaymentCommand`
   - Stock fail -> publish `OrderCancelledEvent`
5. Accounting nhan payment command:
   - Thanh cong -> publish `PaymentProcessedEvent`
   - That bai -> publish `PaymentFailedEvent`
6. Saga ket thuc:
   - Payment ok -> `OrderCompletedEvent`
   - Payment fail -> `OrderCancelledEvent`
7. OrderStatus consumer cap nhat trang thai order trong DB.

## 5) Tranh duplicate side effects

Da su dung cac co che:

- Outbox pattern cho event publish.
- Retry + delayed redelivery trong MassTransit.
- `UseInMemoryOutbox` tren receive endpoints de ngan publish trung trong 1 consume pipeline retry.
- Idempotency theo business key (`OrderId`) trong consumers quan trong.

## 6) Data ownership

- `OrderService`: source of truth cua order status/line items + saga state + outbox.
- `InventoryService`: source of truth cua so luong ton.
- `AccountingService`: source of truth cua invoice/payment result.
- `AuthService`: source of truth cua user/token.
- `NotificationService`: khong so huu transaction core, chu yeu push real-time.

Khong cho phep service khac ghi truc tiep vao DB cua service khac.

## 7) Vai tro cua ApiGateway

- Dinh tuyen route `/api/*` vao dung backend.
- Trung tam auth enforcement o boundary (kem auth tai downstream).
- Co the them rate limiting, caching, canary routing trong cac pha tiep theo.

## 8) Observability theo thuc te

- Health endpoint chuan: `/health` tren tung API.
- Gateway co HealthChecks UI de nhin nhanh tinh trang service.
- Structured logs qua Serilog + correlation id `X-Correlation-ID`.
- OpenTelemetry metrics da duoc bat; tracing la buoc nen nang cap tiep theo.

## 9) Trade-offs hien tai

- Uu tien don gian de hoc va de chay local full flow.
- Chua di sau vao service mesh, distributed tracing full, va secret manager.
- Da dat nen tang tot cho viec nang cap production dần.

## 10) So do text nhanh

`Frontend -> ApiGateway -> OrderService -> (Outbox) -> RabbitMQ -> Inventory/Accounting/Saga -> OrderStatus -> Notification`

Ban nen doc tiep file `MICROSERVICE_DETAILED_DESIGN.md` de thay design tung service va contract cu the.

