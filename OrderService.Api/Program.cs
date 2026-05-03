using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using MassTransit;
using OrderService.Application.Commands.CreateOrder;
using OrderService.Domain.Repositories;
using OrderService.Infrastructure.Data;
using OrderService.Infrastructure.Data.Repositories;
using SharedKernel.Logging;
using SharedKernel.Health;
using SharedKernel.Middleware;
using Serilog;
using Elastic.Clients.Elasticsearch;
using OrderService.Api.Outbox;
using OrderService.Api.Consumers;
using OrderService.Application.Consumers;
using OrderService.Application.Sagas;
using OpenTelemetry.Resources;
using OpenTelemetry.Metrics;
using SharedKernel;
using SharedKernel.Outbox;

// Khởi tạo một builder để cấu hình ứng dụng Web API
// (Tương tự như việc chuẩn bị nguyên vật liệu trước khi xây nhà)
var builder = WebApplication.CreateBuilder(args);

// Cấu hình Serilog để ghi log (nhật ký hoạt động của hệ thống)
// Mục tiêu: ghi log có cấu trúc chuẩn, dễ tìm kiếm hơn trên các hệ thống như ElasticSearch thay vì chỉ ghi log ra màn hình console mặc định
builder.Host.UseSerilog(SerilogExtensions.ConfigureLogger);

// Đăng ký các dịch vụ (services) vào vùng chứa (container).
// 1. AddControllers: Đăng ký các Controller - Đây là nơi tiếp nhận các request (yêu cầu) từ phía Frontend gởi tới
builder.Services.AddControllers();

// 2. Swagger: Đăng ký dịch vụ để hỗ trợ tạo tài liệu API tự động. Swagger giúp tạo ra một trang web (UI) có sẵn để ta dễ dàng test các API ngay trên trình duyệt mà không cần cài Postman
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Register Health Checks
builder.Services.AddStandardHealthChecks(builder.Configuration);

// OpenTelemetry (Tracing + Metrics)
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddAttributes(new[] { new KeyValuePair<string, object>("service.name", "OrderService") }))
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
// Cấu hình Bảo mật cho hệ thống: Sử dụng JWT (JSON Web Token) để xác thực người dùng.
// Nghĩa là người dùng/hệ thống khác phải cung cấp một cái token (thẻ bài) hợp lệ trong mỗi request thì mới được gọi các API của Service này.
var jwtKey = builder.Configuration["JwtSettings:Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
{
    throw new InvalidOperationException("Missing JwtSettings:Key. Provide via env var JwtSettings__Key.");
}
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Cấu hình các tiêu chí để kiểm tra xem "thẻ bài" (token) có phải là hàng thật không
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true, // Kiểm tra người cấp phát token có đúng không
            ValidateAudience = true, // Kiểm tra người được cấp phát token có đúng không
            ValidateLifetime = true, // Kiểm tra xem token còn hạn sử dụng không (không bị hết hạn thì mới xài được)
            ValidateIssuerSigningKey = true, // Kiểm tra chữ ký bảo mật của token xem có bị làm giả hay không
            ValidIssuer = builder.Configuration["JwtSettings:Issuer"], // Tên người cấp phát hợp lệ được lấy từ file cấu hình (appsettings.json)
            ValidAudience = builder.Configuration["JwtSettings:Audience"], // Tên đối tượng hợp lệ
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)) // Cung cấp chìa khóa bí mật để giải mã bảo mật chữ ký
        };
    });

// Configure EF Core with PostgreSQL
// Kết nối với cơ sở dữ liệu PostgreSQL thông qua Entity Framework Core (1 ORM mạnh mẽ trong .NET)
// Giúp cho việc tương tác với database dễ dàng hơn thông qua các class C# mà không cần viết lệnh SQL dài dòng
builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Dependency Injection (Tiêm phụ thuộc)
// Đăng ký các Interface/Class vào vùng chứa (container) để khi nào ở đâu cần thì hệ thống sẽ tự động cung cấp (không cần phải dùng từ khóa `new`)

// 1. Đăng ký Unit of Work để quản lý các transaction (giao dịch). Đảm bảo lưu dữ liệu an toàn, nếu có bước nào xảy ra lỗi thì hệ thống sẽ tự động hoàn tác (rollback) lại như ban đầu.
builder.Services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<OrderDbContext>());

// 2. Đăng ký OrderRepository để gom chung các thao tác riêng biệt dùng để làm việc với bảng Order (Thêm, Sửa, Xóa, Lấy dữ liệu...)
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IOutboxStore, OutboxStore>();
builder.Services.AddHostedService<OutboxPublisherService>();
builder.Services.AddHttpContextAccessor();

// Configure MediatR
// Đăng ký thư viện MediatR để áp dụng mô hình CQRS (Tách biệt logic Đọc và Ghi).
// MediatR đóng vai trò như một người đưa thư trung gian, giúp các file mã nguồn giao tiếp với nhau lỏng lẻo hơn bằng cách gửi các "Tin nhắn" (Request/Command/Query)
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(CreateOrderCommand).Assembly));

// Configure Elasticsearch CQRS Query DB
// Cấu hình kết nối tới Elasticsearch - một hệ quản trị Database NoSQL chuyên dùng để tìm kiếm dữ liệu lớn cực nhanh.
// Ở đây ta dùng Elasticsearch làm database dành riêng cho việc Đọc (Read/Query) nhằm tối ưu hiệu năng tốc độ phản hồi cho người dùng (đúng chuẩn mô hình CQRS)
var elasticUrl = builder.Configuration["Elasticsearch:Url"];
var elasticSettings = new ElasticsearchClientSettings(new Uri(elasticUrl ?? "http://localhost:9200"))
    .DefaultIndex(builder.Configuration["Elasticsearch:DefaultIndex"] ?? "orders");
builder.Services.AddSingleton(new ElasticsearchClient(elasticSettings)); // Sử dụng `AddSingleton` vì mình chỉ cần 1 kết nối duy nhất xài xuyên suốt cả app

// Configure MassTransit with RabbitMQ
// Cấu hình hệ thống Message Broker (RabbitMQ) thông qua thư viện MassTransit.
// Đây là "Bưu điện trung tâm" giúp các Microservice trong hệ thống gửi tin nhắn giao tiếp bất đồng bộ với nhau (Dạng Publisher & Subscriber)
builder.Services.AddMassTransit(x =>
{
    // Register State Machine Saga
    x.AddSagaStateMachine<OrderStateMachine, OrderState>()
        .EntityFrameworkRepository(r =>
        {
            r.ExistingDbContext<OrderDbContext>();
        });

    // Đăng ký Consumer (Người nhận tin). Ở đây nhận những tin nhắn có Đơn hàng mới nằm trong RabbitMQ OrderToElasticsearchConsumerđể tự động lưu sang qua bên Elasticsearch.
    x.AddConsumer<OrderToElasticsearchConsumer>();
    x.AddConsumer<OrderStatusConsumer>();

    // Cấu hình cách thức kết nối với "bưu điện" RabbitMQ
    x.UsingRabbitMq((context, cfg) =>
    {
        var rabbitHost = builder.Configuration["RabbitMq:Host"];
        var rabbitVHost = builder.Configuration["RabbitMq:VirtualHost"] ?? "/";
        var rabbitUser = builder.Configuration["RabbitMq:Username"];
        var rabbitPass = builder.Configuration["RabbitMq:Password"];
        if (string.IsNullOrWhiteSpace(rabbitHost) || string.IsNullOrWhiteSpace(rabbitUser) || string.IsNullOrWhiteSpace(rabbitPass))
        {
            throw new InvalidOperationException("Missing RabbitMq settings. Provide RabbitMq__Host, RabbitMq__Username, RabbitMq__Password.");
        }

        cfg.Host(rabbitHost, rabbitVHost, h =>
        {
            h.Username(rabbitUser);
            h.Password(rabbitPass);
        });

        // Resilience: retry & redelivery; failed messages go to _error queue (DLQ pattern)
        cfg.UseDelayedRedelivery(r => r.Intervals(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(30)));
        cfg.UseMessageRetry(r => r.Interval(3, TimeSpan.FromSeconds(5)));
        cfg.UseInMemoryOutbox(context);

        // Tự động cấu hình các trạm nhận (Endpoints) 
        cfg.ConfigureEndpoints(context);
    });
});

// Chạy hàm Build để tạo ra đối tượng app. (Kết thúc phần chuận bị dịch vụ - Báo cáo xong!)
var app = builder.Build();

// Apply migrations on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    await db.Database.MigrateAsync();
    await OrderDbPartitionInitializer.EnsureAsync(db);
}

// ==========================================================================
// Xây dựng Pipeline xử lý Request & Response (Hành lang đi vào của một dữ liệu)
// Kể từ dòng này, các cấu hình tạo thành một đường ống đi từ trên xuống dưới.
// ==========================================================================

// 1. Middlewares xử lý lỗi toàn cục. Nếu bất cứ đâu trong dự án có lỗi văng ra, nó sẽ chạy qua hàm này để gom chung bắt lỗi chuẩn hóa 1 thể rồi trả về cho phía Frontend hiểu.
app.UseMiddleware<GlobalExceptionMiddleware>();

// Cấu hình Pipeline cho HTTP Request.
// Nếu Môi trường đang chạy phục vụ cho Lập trình viên Code (Development), thì sẽ bật cái thanh công cụ Swagger UI lên để test API cho tiện.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// 2. Authentication: Xác thực danh tính người dùng (Kiểm tra xem cái token được gửi lên có hợp lệ hay không)
app.UseAuthentication();

// 3. Authorization: Phân quyền Authorization (Sau khi biết Mày là ai, thì kiểm tra xem Mày có quyền hạn thực hiện chức năng này hay không)
app.UseAuthorization();

// Map Health Checks
app.MapStandardHealthChecks();

// 4. MapControllers: Dựa vào đường dẫn link URL, hệ thống sẽ ánh xạ (map) chạy đúng tới Controller tương ứng xử lý yêu cầu đó.
app.MapControllers();

// Khởi chạy vòng lặp bắt đầu nhận và xử lý sự kiện trong API !
app.Run();
