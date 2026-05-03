using System;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using InventoryService.Infrastructure.Data;
using SharedKernel.Events;

namespace InventoryService.Api.Consumers;

public class ReserveStockConsumer : IConsumer<ReserveStockCommand>
{
    private readonly InventoryDbContext _dbContext;
    private readonly IDistributedCache _cache;
    private readonly ILogger<ReserveStockConsumer> _logger;

    public ReserveStockConsumer(
        InventoryDbContext dbContext,
        IDistributedCache cache,
        ILogger<ReserveStockConsumer> logger)
    {
        _dbContext = dbContext;
        _cache = cache;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ReserveStockCommand> context)
    {
        var message = context.Message;
        _logger.LogInformation("Processing stock reservation for Order: {OrderId}", message.OrderId);

        try
        {
            if (message.Items == null || message.Items.Count == 0)
            {
                await context.Publish(new StockReservationFailedEvent(message.OrderId, "Order has no items"), context.CancellationToken);
                return;
            }

            foreach (var item in message.Items)
            {
                var inventoryItem = await _dbContext.InventoryItems.FirstOrDefaultAsync(i => i.Id == item.ProductId, context.CancellationToken);
                if (inventoryItem == null)
                {
                    await context.Publish(new StockReservationFailedEvent(message.OrderId, $"Product {item.ProductId} not found"), context.CancellationToken);
                    return;
                }

                if (inventoryItem.AvailableQuantity < item.Quantity)
                {
                    await context.Publish(new StockReservationFailedEvent(message.OrderId, $"Insufficient stock for {item.ProductId}"), context.CancellationToken);
                    return;
                }

                inventoryItem.DeductQuantity(item.Quantity);
                
                // Sync cache
                string cacheKey = $"inventory_{item.ProductId}";
                await _cache.SetStringAsync(cacheKey, inventoryItem.AvailableQuantity.ToString(), context.CancellationToken);
            }

            await _dbContext.SaveChangesAsync(context.CancellationToken);

            _logger.LogInformation("Stock reserved successfully for Order: {OrderId}", message.OrderId);
            await context.Publish(new StockReservedEvent(message.OrderId), context.CancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reserve stock for Order: {OrderId}", message.OrderId);
            await context.Publish(new StockReservationFailedEvent(message.OrderId, ex.Message), context.CancellationToken);
        }
    }
}
