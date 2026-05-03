using System.Threading;
using System.Threading.Tasks;

namespace SharedKernel.Outbox;

public interface IOutboxStore
{
    Task EnqueueAsync<T>(T message, string? correlationId = null, CancellationToken cancellationToken = default) where T : class;
}

