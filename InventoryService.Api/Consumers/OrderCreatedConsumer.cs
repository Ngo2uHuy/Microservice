using System;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using InventoryService.Infrastructure.Data;
using SharedKernel.Events;

namespace InventoryService.Api.Consumers
{
    public class OrderCreatedConsumer : IConsumer<OrderCreatedEvent>
    {
        private readonly InventoryDbContext _dbContext;
        private readonly IDistributedCache _cache;
        private readonly ILogger<OrderCreatedConsumer> _logger;

        public OrderCreatedConsumer(
            InventoryDbContext dbContext,
            IDistributedCache cache,
            ILogger<OrderCreatedConsumer> logger)
        {
            _dbContext = dbContext;
            _cache = cache;
            _logger = logger;
        }

        // Hàm Consume: Đây là "Đôi tai" của Dịch vụ Kho. 
        // Bất cứ khi nào thằng RabbitMQ la lên: "Có đơn hàng mới OrderCreatedEvent kìa!", hàm này sẽ tự động bị đánh thức và chạy.
        public async Task Consume(ConsumeContext<OrderCreatedEvent> context)
        {
            var correlationId = context.Headers.Get<string>("X-Correlation-ID") ?? Guid.NewGuid().ToString("N");
            using (Serilog.Context.LogContext.PushProperty("CorrelationId", correlationId))
            {
                var message = context.Message;
                // Idempotency: avoid double-processing when message is redelivered
                var inboxKey = $"inbox_order_created_{message.EventId}";
                var alreadyProcessed = await _cache.GetStringAsync(inboxKey);
                if (!string.IsNullOrWhiteSpace(alreadyProcessed))
                {
                    _logger.LogWarning("Bỏ qua message trùng (EventId): {EventId} (OrderId): {OrderId}", message.EventId, message.OrderId);
                    return;
                }

                _logger.LogInformation("Nhận được tín hiệu Đơn hàng mới (OrderId): {OrderId} (EventId): {EventId}", message.OrderId, message.EventId);

                // Duyệt qua từng món hàng mà khách mua
                foreach (var item in message.Items)
                {
                    // [Pattern] Redis Caching: Kiểm tra kho phụ (Bộ nhớ đệm RAM) trước
                    // Dành cho người mới: Database (Postgres) giống nhà kho ở xa, Redis giống cái sổ tay ở ngay bàn làm việc.
                    // Đọc sổ tay luôn nhanh gấp ngàn lần chạy tới kho. Do đó ta lưu số lượng hàng vào Redis.
                    string cacheKey = $"inventory_{item.ProductId}";
                    var cachedQuantity = await _cache.GetStringAsync(cacheKey);

                    // Lấy thông tin thật từ Database lên
                    var inventoryItem = await _dbContext.InventoryItems.FirstOrDefaultAsync(i => i.Id == item.ProductId);
                    if (inventoryItem == null)
                    {
                        _logger.LogWarning("Sản phẩm {ProductId} không hề tồn tại trong kho nhà mình.", item.ProductId);
                        continue;
                    }

                    // Logic nghiệp vụ: Trừ bớt số lượng đi
                    inventoryItem.DeductQuantity(item.Quantity);
                    
                    // Đồng bộ lại con số lượng mới thu được ghi ngược lên sổ tay RAM (Redis Cache)
                    await _cache.SetStringAsync(cacheKey, inventoryItem.AvailableQuantity.ToString());
                }

                // Lưu tất cả biến động vào Database chính thức (Mọi món bị trừ tiền)
                await _dbContext.SaveChangesAsync();

                // Mark processed (store in Redis as inbox)
                await _cache.SetStringAsync(inboxKey, DateTime.UtcNow.ToString("O"), new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(7)
                });

                _logger.LogInformation("Kho đã bị trừ xong xuôi cho đơn hàng: {OrderId}", message.OrderId);
            }
        }
    }
}
