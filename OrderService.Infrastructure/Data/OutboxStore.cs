using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SharedKernel.Outbox;

namespace OrderService.Infrastructure.Data;

public sealed class OutboxStore : IOutboxStore
{
    private readonly OrderDbContext _db;

    public OutboxStore(OrderDbContext db)
    {
        _db = db;
    }

    public Task EnqueueAsync<T>(T message, string? correlationId = null, CancellationToken cancellationToken = default) where T : class
    {
        var payload = JsonSerializer.Serialize(message, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        _db.OutboxMessages.Add(new OutboxMessage
        {
            Type = typeof(T).FullName ?? typeof(T).Name,
            PayloadJson = payload,
            CorrelationId = correlationId
        });
        return Task.CompletedTask;
    }
}

