# Phase Checklist - Mega E2E Training

Checklist de ban code theo phase. Muc tieu la lam den dau chac den do, khong vo tran.

## Phase 0 - Setup baseline

- [ ] Chay duoc infrastructure local (Postgres, Redis, RabbitMQ, Elasticsearch).
- [ ] Tat ca services start ok va migrate DB thanh cong.
- [ ] JWT config thong nhat (`Issuer`, `Audience`, `Key`) cho Gateway + services.
- [ ] Gateway route den tat ca services + notification hub.
- [ ] Health check endpoint cua tung service tra ve OK.

## Phase 1 - Auth + Access control

- [ ] `AuthService` co `login`, `refresh`, `revoke`, `register`.
- [ ] `register` map dung route.
- [ ] Endpoint nhay cam co `[Authorize]` + role policy.
- [ ] Frontend hoac Postman goi qua Gateway nhan 401 khi token sai.
- [ ] Correlation ID duoc forward qua gateway.

## Phase 2 - Order write path + outbox

- [ ] `CreateOrderCommand` validate input.
- [ ] Save `Order` + `OrderItems` thanh cong.
- [ ] Ghi outbox `OrderCreatedEvent` trong cung transaction.
- [ ] Outbox publisher publish event thanh cong.
- [ ] Co retry khi publish fail tam thoi.

## Phase 3 - Saga orchestration

- [ ] Saga start khi nhan `OrderCreatedEvent`.
- [ ] Transition `Pending -> StockReserved -> Completed`.
- [ ] Fail branch: stock fail -> cancelled.
- [ ] Fail branch: payment fail -> cancelled.
- [ ] Timeout branch duoc handle (stock/payment timeout).

## Phase 4 - Inventory service

- [ ] `ReserveStockConsumer` consume command va tru kho.
- [ ] Publish `StockReservedEvent` neu thanh cong.
- [ ] Publish `StockReservationFailedEvent` neu that bai.
- [ ] Co idempotency (dedup) de tranh tru kho 2 lan.
- [ ] Redis cache duoc sync sau khi update DB.

## Phase 5 - Accounting service

- [ ] `ProcessPaymentConsumer` consume command.
- [ ] Tao invoice 1 lan duy nhat / order.
- [ ] Publish `PaymentProcessedEvent` hoac `PaymentFailedEvent`.
- [ ] Co idempotency theo `OrderId`/`EventId`.
- [ ] Hangfire reconciliation job chay duoc.

## Phase 6 - Read model + query

- [ ] `OrderToElasticsearchConsumer` index document.
- [ ] Query list order nhanh va co filter co ban.
- [ ] Query detail theo order id.
- [ ] (Optional) Query processing timeline.
- [ ] Read side eventual consistency duoc mo ta ro.

## Phase 7 - Notification realtime

- [ ] Tao `OrderStatusChangedEvent` (neu chua co).
- [ ] Notification service consume event status.
- [ ] Push SignalR den client theo user/group.
- [ ] Frontend nhan duoc update status realtime.
- [ ] Co fallback polling neu websocket mat ket noi.

## Phase 8 - Reliability hardening

- [ ] Outbox + Inbox duoc ap dung day du.
- [ ] Retry + delayed redelivery config hop ly.
- [ ] DLQ monitor duoc.
- [ ] Compensation release stock khi payment fail.
- [ ] Error logs co `CorrelationId` de truy vet.

## Phase 9 - Partition + data growth

- [ ] Parent table partitioned cho `Orders`, `Invoices`, `order_outbox`.
- [ ] Startup initializer tao partition current + next month.
- [ ] Co script tao partition ahead-of-time.
- [ ] Co chinh sach archive partition cu.
- [ ] Test query va insert sau partition migration.

## Phase 10 - Observability + operations

- [ ] OpenTelemetry trace xuyen suot e2e.
- [ ] Metrics co throughput, latency, failed events.
- [ ] Dashboard health + queue depth + error rate.
- [ ] Runbook su co (Rabbit down, DB slow, duplicate storm).
- [ ] Alerting co nguong ro rang.

## Gate de sang production-like

- [ ] 3 E2E path pass: happy, stock fail, payment fail.
- [ ] Test duplicate event pass.
- [ ] Khong co compile warning critical.
- [ ] Secret khong hardcode.
- [ ] Team doc va hieu duoc event matrix + runbook.
