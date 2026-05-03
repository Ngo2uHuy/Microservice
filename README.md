# ERP Microservices

Solution .NET 10 gồm nhiều dịch vụ (Order, Accounting, Inventory, Notification), API Gateway (YARP) và `SharedKernel`. Cơ sở hạ tầng hỗ trợ: PostgreSQL, Redis, RabbitMQ, Kafka (xem `docker-compose.yml`).

## Yêu cầu

- [.NET SDK 10](https://dotnet.microsoft.com/download) (ví dụ `10.0.102` trở lên)
- (Tuỳ chọn) Docker / Docker Compose — chạy Postgres, RabbitMQ, v.v.
- (Tuỳ chọn) Kubernetes cluster + `kubectl`
- (Tuỳ chọn) Jenkins với agent Linux và plugin Docker / Kubernetes credentials

## Build và chạy nhanh (local)

Từ thư mục gốc repository:

```powershell
dotnet restore ErpMicroservices.sln
dotnet build ErpMicroservices.sln
dotnet test ErpMicroservices.sln
```

Unit test (xUnit + Moq) nằm trong thư mục `tests/`: `OrderService.Application.Tests`, `AccountingService.Application.Tests`.

### 1. Hạ tầng (Docker Compose)

```powershell
docker compose up -d
```

- PostgreSQL: `localhost:5432` (user/password/db trong `docker-compose.yml`)
- RabbitMQ AMQP: `5672`, giao diện quản trị: `http://localhost:15672` (guest/guest)
- Redis: `6379`
- Kafka: `9092` (kèm Zookeeper)

Cấu hình chuỗi kết nối trong `appsettings.json` / `appsettings.Development.json` của từng API cần khớp với các dịch vụ trên (ví dụ host `localhost` khi chạy API trên máy, hoặc tên service khi API cũng chạy trong Docker).

### 2. Chạy từng API (development)

Mỗi lệnh chạy trong terminal riêng:

| Dịch vụ | Lệnh | HTTP (mặc định) |
|--------|------|------------------|
| API Gateway | `dotnet run --project ApiGateway/ApiGateway.csproj` | http://localhost:5211 |
| Order Service | `dotnet run --project OrderService.Api/OrderService.Api.csproj` | http://localhost:5218 |
| Accounting Service | `dotnet run --project AccountingService.Api/AccountingService.Api.csproj` | http://localhost:5072 |
| Inventory Service | `dotnet run --project InventoryService.Api/InventoryService.Api.csproj` | http://localhost:5136 |
| Notification Service | `dotnet run --project NotificationService.Api/NotificationService.Api.csproj` | http://localhost:5268 |

Swagger UI (Development): thường tại `/swagger` trên từng API có bật Swashbuckle.

**Lưu ý:** `OrderService.Api` cấu hình MassTransit/RabbitMQ với host `localhost` trong `Program.cs`. Khi Order Service chạy trong container, cần đổi sang hostname RabbitMQ trong mạng Docker (ví dụ `rabbitmq`).

### 3. Frontend (Vue 3)

Thư mục `Frontend`: **Vue 3 + Vite + Pinia + Vue Router + Axios**, đăng nhập JWT qua ApiGateway (`POST /api/auth/login`, mật khẩu mock `123`), token gửi kèm `POST /api/orders`.

```powershell
cd Frontend
npm install
npm run dev
```

Chạy **ApiGateway** (`http://localhost:5211`) và **OrderService.Api** (`http://localhost:5218`) trước; Vite proxy `/api` → gateway. Chi tiết: `Frontend/README.md`.

---

## Docker — build Order Service

Context build phải là **thư mục gốc** repository (để có `ErpMicroservices.sln` và các project phụ thuộc):

```powershell
docker build -f OrderService.Api/Dockerfile -t your-registry/erp-order-service:latest .
```

Image chạy ứng dụng trên cổng **8080** (`ASPNETCORE_URLS=http://+:8080`).

---

## Jenkins

File `Jenkinsfile` minh hoạ pipeline:

1. **Checkout** mã nguồn  
2. **Build & Test:** `dotnet build` / `dotnet test` trên `ErpMicroservices.sln`  
3. **Docker Build & Push:** build `OrderService.Api/Dockerfile` từ context `.`, đẩy image lên registry  
4. **Deploy Kubernetes:** thay placeholder `__IMAGE__` trong manifest deployment, rồi `kubectl apply`

### Credentials cần cấu hình trong Jenkins

- `docker-hub-credentials` — đăng nhập registry Docker (điều chỉnh URL registry trong `docker.withRegistry` nếu không dùng Docker Hub).  
- `k8s-config` — kubeconfig để plugin Kubernetes CLI hoạt động.

### Ghi chú `sed`

Bước deploy dùng `sed` kiểu Unix; agent Jenkins nên là **Linux**. Nếu dùng agent Windows, cần đổi sang lệnh tương đương (PowerShell) hoặc chạy stage deploy trong container Linux.

---

## Kubernetes

### Cân bằng tải và reverse proxy

Trong mô hình này có **hai tầng reverse proxy / phân tải**:

1. **Ingress** (`k8s/ingress.yaml`) — reverse proxy ở **biên cluster** (cần [Ingress Controller](https://kubernetes.github.io/ingress-nginx/deploy/), ví dụ ingress-nginx). Nhận HTTP từ bên ngoài và chuyển tới Service `api-gateway`. Controller thường chạy nhiều Pod + Service kiểu LoadBalancer/NodePort nên cũng chịu tải phía edge.
2. **ApiGateway (YARP)** — reverse proxy **trong ứng dụng**: đọc đường dẫn (`/api/orders/...`, `/api/inventory/...`, …) và proxy tới các Service nội bộ. Cấu hình DNS cluster trong `ApiGateway/appsettings.Kubernetes.json` (khi `ASPNETCORE_ENVIRONMENT=Kubernetes`).
3. **Service kiểu ClusterIP** (ví dụ `order-service`, `api-gateway`) — **kube-proxy** phân phối round-robin tới các **Pod** khi bạn tăng `replicas` (đã đặt `replicas: 2` cho order-service và api-gateway trong manifest mẫu).

Luồng tổng quát: `Client → Ingress → Service api-gateway → Pod Gateway (YARP) → Service backend → Pod microservice`.

Build image gateway (context = thư mục gốc repo):

```powershell
docker build -f ApiGateway/Dockerfile -t your-registry/erp-api-gateway:latest .
```

Trong manifest gateway, thay `__GATEWAY_IMAGE__` bằng image thật (tương tự `__IMAGE__` cho order-service).

### Manifest

| File | Vai trò |
|------|---------|
| `k8s/order-service-deployment.yaml` | Order API, image `__IMAGE__` |
| `k8s/order-service-service.yaml` | Service nội bộ, LB tới các Pod order |
| `k8s/api-gateway-deployment.yaml` | Gateway YARP, image `__GATEWAY_IMAGE__`, `replicas: 2` |
| `k8s/api-gateway-service.yaml` | Service cluster cho gateway |
| `k8s/ingress.yaml` | Ingress host `erp.local` → `api-gateway:80` (đổi `host` / `ingressClassName` theo cluster) |

Trước khi apply, tạo Secret (ví dụ) chứa chuỗi kết nối PostgreSQL:

```bash
kubectl create secret generic db-secrets \
  --from-literal=order_db_conn='Host=...;Database=...;Username=...;Password=...'
```

Cần có Service tên `inventory-service` và `accounting-service` (Deployment tương ứng) trong **cùng namespace** với gateway, hoặc chỉnh `appsettings.Kubernetes.json` / dùng FQDN dạng `http://ten-service.ten-namespace.svc.cluster.local`.

Thứ tự apply gợi ý (backend trước, gateway và ingress sau):

```bash
kubectl apply -f k8s/order-service-deployment.yaml
kubectl apply -f k8s/order-service-service.yaml
# ... inventory, accounting khi đã có image + manifest
kubectl apply -f k8s/api-gateway-deployment.yaml
kubectl apply -f k8s/api-gateway-service.yaml
kubectl apply -f k8s/ingress.yaml
```

Trỏ `erp.local` tới IP LoadBalancer Ingress hoặc NodePort (hoặc dùng `curl -H "Host: erp.local" http://<node-ip>`). Điều chỉnh `replicas`, `resources`, TLS (`spec.tls` trên Ingress) theo môi trường.

---

## Kiến trúc code (Accounting)

`AccountingService.Application` không tham chiếu trực tiếp `AccountingService.Infrastructure`. Lưu hoá đơn dùng `IInvoiceRepository` + `IUnitOfWork` (`SharedKernel`); triển khai nằm trong Infrastructure và đăng ký DI trong `AccountingService.Api`.

---

## Production readiness checklist

### 1) Auth

**Hiện tại (demo):**
- Login nằm ở `ApiGateway` (`POST /api/auth/login`)
- Password mock `123`
- Gateway tự phát hành JWT

**Khuyến nghị production:**
- Tách riêng `Auth Service` hoặc dùng Identity Provider (Keycloak / IdentityServer)
- Luồng chuẩn: `Frontend -> Auth Service -> JWT`, sau đó `Frontend -> API Gateway -> microservices`
- Hạn chế để Gateway xử lý login để tránh gateway phình to, khó scale riêng auth, thiếu chuẩn OAuth2/SSO/refresh token

### 2) JWT flow

**Đã có:**
- Frontend lưu JWT và tự gắn `Authorization: Bearer <token>`
- Gateway proxy request
- Service downstream xác thực bằng `[Authorize]`

**Nên bổ sung:**
- Refresh token flow
- Expired token handling rõ ràng (silent refresh / redirect chuẩn)
- RBAC chi tiết hơn (role + permission)

### 3) API Gateway

**Đã có:**
- Reverse proxy theo route (`/api/orders`, `/api/inventory`, `/api/accounting`)

**Nên bổ sung:**
- Rate limiting
- Circuit breaker / retry policy (Polly)
- Request/response logging có correlation id (Serilog)

### 4) CQRS + MediatR

**Đã có:**
- Flow `Controller -> Command/Query -> Handler -> Repository`
- Read side đã tận dụng Elasticsearch cho query

**Nên duy trì/tách rõ thêm:**
- Ranh giới `Command (write)` và `Query (read)` rõ ràng ở mọi service

### 5) Event-driven (RabbitMQ)

**Đã có:**
- `OrderCreatedEvent`
- Consumer cho Inventory và Elasticsearch

**Bắt buộc thêm khi production:**
- Idempotency để tránh xử lý trùng message (ví dụ trừ kho 2 lần)
- EventId + cơ chế deduplicate
- Retry policy + Dead Letter Queue (DLQ)

### 6) Async worker

**Đã có:**
- Worker consumer theo event ở Inventory/Order

**Nên bổ sung:**
- Failure handling rõ ràng (retry có kiểm soát, log lỗi, cảnh báo)
- Không giả định event luôn xử lý thành công ngay lần đầu

### 7) Scheduled jobs (Hangfire)

**Đã có:**
- Daily reconciliation job trong `AccountingService.Api`

**Nên bổ sung:**
- Retry policy cho job
- Alerting khi job fail (email/Slack/Webhook)

### 8) Năng lực vận hành production còn thiếu

- **Observability:** central logging (ELK), tracing (OpenTelemetry), metrics (Prometheus + Grafana)
- **Security:** service nội bộ không public trực tiếp; chạy private network (Docker/K8s)
- **Config/Secrets:** không hardcode secret/JWT key, dùng env vars hoặc secret manager
- **CI/CD:** pipeline build -> test -> deploy tự động, có quality gate

---

## Các thay đổi đã xử lý (tóm tắt)

- Thêm `ErpMicroservices.sln` (định dạng `.sln` cổ điển) để build/Jenkins thống nhất.  
- Gói **Swashbuckle.AspNetCore** cho Swagger; **MassTransit** cho Order Application; **Newtonsoft.Json** 13.x để loại bỏ cảnh báo lỗ hổng từ transitive dependency cũ (Hangfire).  
- Sửa cảnh báo nullable trên entity (EF parameterless constructor).  
- `Dockerfile` cho Order Service và tách manifest Service Kubernetes.  
- Thư mục `tests/` — project xUnit cho Application layer (Order, Accounting).

Nếu bạn muốn mở rộng pipeline (build/push tất cả microservice, scan image, Helm chart), có thể bổ sung từng stage tương tự `OrderService.Api`.



Polly resilience (timeout/retry/circuit breaker) cho các HTTP outbound (gateway aggregation + chỗ nào gọi service khác)
Observability sâu hơn: propagate correlation/trace context chuẩn xuyên queue (MassTransit) + log enrichment
Auth production-hardening (revocation, refresh token cleanup job, lockout, etc.)
Bạn gõ “continue” nữa là mình qua Polly + tracing propagation cho message bus.

---

## Design docs de hoc du an

- `SYSTEM_DESIGN_FRONTEND_TO_BACKEND.md` - Toan canh kien truc tu frontend den backend.
- `MICROSERVICE_DETAILED_DESIGN.md` - Design chi tiet tung service, contract va data ownership.
- `LEARNING_PATH_FRONTEND_TO_MICROSERVICES.md` - Lo trinh hoc theo pha de code theo du an that.