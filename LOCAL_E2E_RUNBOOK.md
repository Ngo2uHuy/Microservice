 # Local E2E Runbook

Runbook nay giup ban chay full luong local de training theo thiet ke mega flow.

## 1) Prerequisites

- .NET SDK 10
- Docker Desktop
- Ports free: `5432`, `6379`, `5672`, `15672`, `9200`
- Ports app (default theo repo):
  - Gateway `5211`
  - Auth `5290`
  - Order `5218`
  - Inventory `5136`
  - Accounting `5072`
  - Notification `5268`

## 2) Start infrastructure

Tu root repo:

```powershell
docker compose up -d postgres redis rabbitmq elasticsearch
```

Quick check:

```powershell
docker ps
```

Rabbit UI: `http://localhost:15672` (`guest/guest`).

## 3) Start microservices (6 terminals)

### Terminal 1 - Auth

```powershell
dotnet run --project AuthService.Api/AuthService.Api.csproj
```

### Terminal 2 - Order

```powershell
dotnet run --project OrderService.Api/OrderService.Api.csproj
```

### Terminal 3 - Inventory

```powershell
dotnet run --project InventoryService.Api/InventoryService.Api.csproj
```

### Terminal 4 - Accounting

```powershell
dotnet run --project AccountingService.Api/AccountingService.Api.csproj
```

### Terminal 5 - Notification

```powershell
dotnet run --project NotificationService.Api/NotificationService.Api.csproj
```

### Terminal 6 - Gateway

```powershell
dotnet run --project ApiGateway/ApiGateway.csproj
```

## 4) Health check smoke test

```powershell
curl http://localhost:5211/health
curl http://localhost:5290/health
curl http://localhost:5218/health
curl http://localhost:5136/health
curl http://localhost:5072/health
curl http://localhost:5268/health
```

Tat ca can tra ve healthy/success.

## 5) E2E test script (manual)

### Step A - Dang nhap lay JWT

```powershell
curl -X POST "http://localhost:5211/api/auth/login" `
  -H "Content-Type: application/json" `
  -d "{\"username\":\"admin\",\"password\":\"admin@123\"}"
```

Luu lai `token`.

### Step B - Tao order

```powershell
curl -X POST "http://localhost:5211/api/orders" `
  -H "Content-Type: application/json" `
  -H "Authorization: Bearer <TOKEN>" `
  -H "X-Correlation-ID: training-e2e-001" `
  -d "{
    \"customerId\":\"training-user-1\",
    \"items\":[
      {
        \"productId\":\"11111111-1111-1111-1111-111111111111\",
        \"productName\":\"Keyboard\",
        \"unitPrice\":50,
        \"quantity\":1
      },
      {
        \"productId\":\"22222222-2222-2222-2222-222222222222\",
        \"productName\":\"Mouse\",
        \"unitPrice\":25,
        \"quantity\":2
      }
    ]
  }"
```

Lay `orderId` tu response.

### Step C - Theo doi status order

```powershell
curl -H "Authorization: Bearer <TOKEN>" "http://localhost:5211/api/orders/<ORDER_ID>"
```

Polling moi 2-3 giay den khi status `Completed` hoac `Cancelled`.

### Step D - Kiem tra invoice

```powershell
curl -H "Authorization: Bearer <TOKEN>" "http://localhost:5211/api/invoices"
```

### Step E - Kiem tra Rabbit queues

Vao Rabbit UI:

- queue inventory reserve
- queue accounting process payment
- queue error (`*_error`) neu co

## 6) Expected log timeline
`
Theo `CorrelationId = training-e2e-001`, ban se thay:

1. Gateway forward request.
2. Order save + outbox enqueue.
3. Outbox publish `OrderCreatedEvent`.
4. Saga start.
5. Inventory reserve success/fail.
6. Accounting payment success/fail.
7. Saga final event completed/cancelled.
8. Order status updated.
9. Notification push (neu da wire consumer notification).

## 7) Negative path tests

### Case 1 - Stock fail

- Dat `quantity` vuot ton kho.
- Ky vong:
  - `StockReservationFailedEvent`
  - order `Cancelled`
  - khong co invoice.

### Case 2 - Payment fail

- Tam thoi sua accounting consumer de tra fail.
- Ky vong:
  - `PaymentFailedEvent`
  - order `Cancelled`
  - inventory compensation release stock (neu da implement).

### Case 3 - Duplicate event

- Publish lai cung message/event id (hoac replay tu broker).
- Ky vong:
  - business effect khong lap lai (idempotent).

## 8) Troubleshooting nhanh

- `401 Unauthorized`:
  - check JWT key/issuer/audience thong nhat.
- Order tao duoc nhung saga khong chay:
  - check RabbitMQ connection + consumer registration.
- Inventory/accounting khong consume:
  - check `ReceiveEndpoint` da config chua.
- Outbox khong publish:
  - check background service `OutboxPublisherService`.
- Query order khong thay du lieu:
  - check `OrderToElasticsearchConsumer` + elastic health.

## 9) Cleanup

Dung app:

```powershell
# Ctrl + C trong tung terminal
```

Dung infra:

```powershell
docker compose down
```

Reset du lieu (neu can):

```powershell
docker compose down -v
```
