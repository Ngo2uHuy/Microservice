using System.Linq;
using System.Threading.Tasks;
using Elastic.Clients.Elasticsearch;
using MassTransit;
using Microsoft.Extensions.Logging;
using OrderService.Application.Queries.Models;
using SharedKernel.Events;
using Serilog.Context;

namespace OrderService.Application.Consumers
{
    public class OrderToElasticsearchConsumer : IConsumer<OrderCreatedEvent>
    {
        private readonly ElasticsearchClient _elasticsearchClient;
        private readonly ILogger<OrderToElasticsearchConsumer> _logger;

        public OrderToElasticsearchConsumer(ElasticsearchClient elasticsearchClient, ILogger<OrderToElasticsearchConsumer> logger)
        {
            _elasticsearchClient = elasticsearchClient;
            _logger = logger;
        }

        public async Task Consume(ConsumeContext<OrderCreatedEvent> context)
        {
            var correlationId = context.Headers.Get<string>("X-Correlation-ID") ?? Guid.NewGuid().ToString("N");
            using (Serilog.Context.LogContext.PushProperty("CorrelationId", correlationId))
            {
                var evt = context.Message;
                _logger.LogInformation("Nhận sự kiện tạo đơn hàng {OrderId}. Bắt đầu đồng bộ lên Elasticsearch.", evt.OrderId);

                var document = new OrderDocument
                {
                    Id = evt.OrderId,
                    CustomerId = evt.CustomerId,
                    TotalAmount = evt.TotalAmount,
                    Status = evt.Status,
                    CreatedAt = evt.CreatedAt,
                    Items = evt.Items.Select(i => new OrderItemDocument
                    {
                        ProductId = i.ProductId,
                        ProductName = i.ProductName,
                        UnitPrice = i.UnitPrice,
                        Quantity = i.Quantity
                    }).ToList()
                };

                var response = await _elasticsearchClient.IndexAsync(document, idx => idx.Index("orders"));

                if (response.IsValidResponse)
                {
                    _logger.LogInformation("Đồng bộ đơn hàng {OrderId} lên Elasticsearch thành công.", evt.OrderId);
                }
                else
                {
                    _logger.LogError("Lỗi đồng bộ đơn hàng {OrderId} lên Elasticsearch: {Error}", evt.OrderId, response.DebugInformation);
                }
            }
        }
    }
}
