using System.Text.Json;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrderService.Infrastructure.Data;
using SharedKernel.Events;

namespace OrderService.Api.Outbox;

public sealed class OutboxPublisherService : BackgroundService
{
    private const int MaxAttempts = 10;
    private readonly IServiceProvider _services;
    private readonly ILogger<OutboxPublisherService> _logger;

    public OutboxPublisherService(IServiceProvider services, ILogger<OutboxPublisherService> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
                var publish = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

                var batch = await db.OutboxMessages
                    .Where(x => x.ProcessedAt == null)
                    .OrderBy(x => x.OccurredAt)
                    .Take(20)
                    .ToListAsync(stoppingToken);

                foreach (var msg in batch)
                {
                    try
                    {
                        if (msg.AttemptCount >= MaxAttempts)
                        {
                            msg.ProcessedAt = DateTime.UtcNow;
                            msg.LastError = $"Skipped after reaching max retry attempts ({MaxAttempts}).";
                            continue;
                        }

                        msg.AttemptCount++;

                        if (msg.Type.EndsWith("OrderCreatedEvent", StringComparison.Ordinal))
                        {
                            var evt = JsonSerializer.Deserialize<OrderCreatedEvent>(msg.PayloadJson, new JsonSerializerOptions
                            {
                                PropertyNameCaseInsensitive = true
                            });

                            if (evt is null) throw new InvalidOperationException("Outbox payload deserialized to null.");

                            await publish.Publish(evt, ctx => 
                            {
                                ctx.Headers.Set("X-Correlation-ID", msg.CorrelationId ?? Guid.NewGuid().ToString("N"));
                            }, stoppingToken);
                            msg.ProcessedAt = DateTime.UtcNow;
                            msg.LastError = null;
                        }
                        else
                        {
                            msg.ProcessedAt = DateTime.UtcNow;
                            msg.LastError = $"Unsupported outbox type: {msg.Type}";
                        }
                    }
                    catch (Exception ex)
                    {
                        msg.LastError = ex.Message;
                        _logger.LogError(ex, "Failed publishing outbox message {OutboxId} (attempt {Attempt})", msg.Id, msg.AttemptCount);
                    }
                }

                await db.SaveChangesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Outbox publisher loop error");
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }
}

