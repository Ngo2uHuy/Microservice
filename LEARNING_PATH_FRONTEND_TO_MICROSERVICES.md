# Learning Path Frontend to Microservices

Tai lieu nay la lo trinh hoc theo kieu "code theo du an that", moi pha co bai tap cu the.

## Phase 0 - Chay duoc he thong local

Muc tieu:

- Khoi dong duoc infra + 6 services + frontend.
- Goi duoc API qua gateway.

Lam:

1. Doc `README.md` + `LOCAL_E2E_RUNBOOK.md`.
2. Chay login va tao order bang curl.
3. Xem logs theo `X-Correlation-ID`.

Done khi:

- Tao order thanh cong.
- Health cua tat ca service green.

## Phase 1 - Hieu Frontend layer

Muc tieu:

- Hieu UI goi API nhu the nao.
- Hieu JWT luu va attach ra sao.

Lam:

1. Mo `Frontend/src`:
   - router
   - auth store
   - axios interceptor
   - order form page
2. Ve luong:
   - Login -> luu token -> call protected API.

Bai tap:

- Them man hinh "Order History" goi qua gateway.

## Phase 2 - Hieu Gateway layer

Muc tieu:

- Hieu route mapping va boundary concerns.

Lam:

1. Doc `ApiGateway/Program.cs`.
2. Doc `ApiGateway/appsettings.json`:
   - ReverseProxy Routes/Clusters
   - HealthChecksUI endpoints

Bai tap:

- Them route moi `/api/notifications/*` neu chua co.
- Them 1 policy rate limit rieng cho route nhieu traffic.

## Phase 3 - Hieu Order write flow

Muc tieu:

- Hieu CQRS command side + outbox.

Lam:

1. `OrderService.Api` controller -> command.
2. `OrderService.Application/Commands/CreateOrder`.
3. `OrderService.Infrastructure/Data/OutboxStore`.
4. `OrderService.Api/Outbox/OutboxPublisherService`.

Bai tap:

- Them field business moi vao order (vi du shipping note), di xuyen full stack.

## Phase 4 - Hieu event-driven + saga

Muc tieu:

- Hieu orchestration qua `OrderStateMachine`.

Lam:

1. Doc `OrderStateMachine`.
2. Doc consumers:
   - Inventory reserve
   - Accounting process payment
   - Order status
3. Doi chieu voi `EVENT_MATRIX_TRAINING.md`.

Bai tap:

- Gia lap stock fail, theo doi saga cancel flow.
- Gia lap payment fail, theo doi cancel flow.

## Phase 5 - Hieu data & consistency

Muc tieu:

- Hieu eventual consistency trong microservices.

Lam:

1. Kiem tra order status va invoice sau khi tao order.
2. Kiem tra projection Elasticsearch.
3. Kiem tra idempotency khi replay message.

Bai tap:

- Tao script replay event va verify business effect khong bi lap.

## Phase 6 - Production hardening

Muc tieu:

- Hieu cach dua demo len production.

Lam:

1. Secret management (JWT key, DB connection).
2. Retry + DLQ + alerting.
3. Tracing va metrics dashboard.
4. CI/CD + migration strategy.

Bai tap:

- Tao checklist deploy staging.
- Tao runbook su co "RabbitMQ down", "Postgres slow", "Consumer retry loop".

## Mini roadmap 2 tuan de tu hoc

- Ngay 1-2: Phase 0-1
- Ngay 3-4: Phase 2
- Ngay 5-7: Phase 3
- Ngay 8-10: Phase 4
- Ngay 11-12: Phase 5
- Ngay 13-14: Phase 6 + tong hop

## Cach doc code nhanh de hieu he thong

1. Doc `Program.cs` truoc (composition root).
2. Doc contracts (events/commands) tiep theo.
3. Doc handler/consumer sau cung.
4. Moi lan doc xong 1 luong, tu viet lai sequence bang text.

Neu ban muon, buoc tiep theo toi co the viet them:

- "Design template" de ban tu ve sequence diagram cho moi feature moi.
- "Code kata" theo tung ngay (co bai tap + expected output).

