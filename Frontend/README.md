# ERP Frontend (Vue 3)

- **Vue 3** + **Vite** + **TypeScript** + **Pinia** + **Vue Router** + **Axios**
- **JWT**: đăng nhập qua `POST /api/auth/login` trên ApiGateway (mật khẩu mock: `123`), token lưu `localStorage` và gửi kèm mọi request: `Authorization: Bearer …`
- Trang **Đặt hàng** gọi `POST /api/orders` qua gateway (Order Service yêu cầu `[Authorize]`)

## Chạy dev

1. Chạy **ApiGateway** (mặc định `http://localhost:5211`) và **OrderService.Api** (YARP proxy tới đúng cổng order trong `appsettings`).
2. Trong thư mục `Frontend`:

```bash
npm install
npm run dev
```

Trình duyệt: `http://localhost:5173`. Vite proxy chuyển `/api/*` tới gateway — tránh CORS khi dev.

## Build production

```bash
npm run build
```

Đặt `VITE_API_BASE_URL` trỏ tới URL ApiGateway thật (file `.env.production` hoặc biến môi trường khi build).
