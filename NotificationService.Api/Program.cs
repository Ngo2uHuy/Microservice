using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NotificationService.Api.Hubs;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using SharedKernel.Logging;
using SharedKernel.Health;
using SharedKernel.Middleware;
using Serilog;
using System.Threading.Tasks;
using OpenTelemetry.Resources;
using OpenTelemetry.Metrics;

// Khởi tạo builder để cài đặt các dịch vụ cần thiết cho NotificationService
var builder = WebApplication.CreateBuilder(args);

// Cấu hình Serilog làm công cụ ghi chú hệ thống (xem chi tiết ở OrderService)
builder.Host.UseSerilog(SerilogExtensions.ConfigureLogger);

// Đăng ký các Controller (nhận các request cấu hình)
builder.Services.AddControllers();
// Đăng ký bộ công cụ Swagger để xem và test API
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Register Health Checks
builder.Services.AddStandardHealthChecks(builder.Configuration);

// OpenTelemetry (Tracing + Metrics)
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddAttributes(new[] { new KeyValuePair<string, object>("service.name", "NotificationService") }))
    .WithMetrics(metrics =>
    {
        metrics
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation();

        var otlp = builder.Configuration["OpenTelemetry:OtlpEndpoint"];
        if (!string.IsNullOrWhiteSpace(otlp))
        {
            metrics.AddOtlpExporter(o => o.Endpoint = new Uri(otlp));
        }
    });

// [Pattern] Downstream Service Authentication Configuration
// Cấu hình Đăng nhập (Authentication) thông qua JSON Web Token
var jwtKey = builder.Configuration["JwtSettings:Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
{
    throw new InvalidOperationException("Missing JwtSettings:Key. Provide via env var JwtSettings__Key.");
}
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Khai báo các tiêu chí kiểm tra Token (xem chi tiết như ở OrderService)
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
            ValidAudience = builder.Configuration["JwtSettings:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            RoleClaimType = System.Security.Claims.ClaimTypes.Role // Báo cho hệ thống biết lấy Danh sách quyền(Role) từ thuộc tính nào trong Token
        };
        
        // Phần này nâng cao đặc biệt dành cho SignalR:
        // Vì SignalR dùng giao thức WebSocket, nó gọi trên Web không gửi theo cái Header thông thường
        // Nên cái Token thường được gắn kèm trên thanh link URL (dấu ?access_token=...)
        // Sự kiện dưới đây sẽ lôi cái Token đó ra trong chuỗi query và gán nó vào cho hệ thống xác thực
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"]; // Lấy token từ url
                var path = context.HttpContext.Request.Path;
                
                // Kiểm tra xem có token gửi trên url không VÀ nếu trang truy cập có bắt đầu bằng `/hub/notifications`
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hub/notifications"))
                {
                    context.Token = accessToken; // Ghi đè vào cho hệ thống kiểm tra
                }
                return Task.CompletedTask;
            }
        };
    });

// [Pattern] Real-time communication via WebSockets
// Đăng ký SignalR để giao tiếp thời gian thực, có thông báo báo ngay về màn hình (VD: như cách Facebook gửi 1 thông báo tin nhắn mới mượt mà không cần refresh trang)
builder.Services.AddSignalR();

// Enable CORS for Frontend
// Cấu hình CORS: Do Frontend (Angular/Vue.js) và Backend WebApi chạy trên 2 cổng (Port) máy tính khác nhau, 
// Trình duyệt web mặc định sẽ chặn không cho giao tiếp vì sợ lỗi bảo mật Cross-Origin.
// Đây là cách nói cho phía Server WebAPI biết: "Hãy cấp phép (allow) cho mấy anh Frontend cổng 4200 hoặc 5173 truy cập được lấy dữ liệu từ tao"
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", builder =>
    {
        builder.WithOrigins("http://localhost:4200", "http://localhost:5173") // Dành cho Angular / Vue/React local
               .AllowAnyHeader()  // Cho phép lấy mọi loại header 
               .AllowAnyMethod()  // Cho phép mọi method (GET, POST, PUT, DELETE...)
               .AllowCredentials(); // Bắt buộc phải có để SignalR hoạt động khi xài Credentials (như cookies hoặc Authorization headers qua Websocket)
    });
});

var app = builder.Build(); // Kết thúc setup dịch vụ

// Apply migrations on startup (Notification has no DB, skip)

// ====================================
// Bắt đầu cấu hình Pipeline request:
// ====================================

// 1. Áp dụng Middleware xử lý toàn bộ lỗi nếu có văng ra (trả json chuẩn thay vì ném chữ thô ráp đỏ lòm)
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// 2. Kích hoạt bộ lọc chống nguồn bậy bạ (CORS - Đã cấu hình ở trên)
// (Lưu ý: Thường quy định UseCors để trước UseAuthentication)
app.UseCors("AllowFrontend");

// 3. Phân quyền xem là ai (Authentication)
app.UseAuthentication();
// 4. Kiểm tra làm được những gì (Authorization)
app.UseAuthorization();
// 5. Điều hướng API
app.MapStandardHealthChecks();
app.MapControllers();

// 6. Map SignalR Hub
// Đăng ký đường dây đường dẫn `/hub/notifications` để dành riêng cho websocket kết nối vào
// Khi client truy cập vào đây thì kết nối tới phòng chat `NotificationHub`
app.MapHub<NotificationHub>("/hub/notifications");

// Chạy Ứng Dụng lên!
app.Run();
