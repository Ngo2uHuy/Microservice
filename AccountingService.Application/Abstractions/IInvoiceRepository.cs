using System.Threading;
using System.Threading.Tasks;
using AccountingService.Domain.Entities;

namespace AccountingService.Application.Abstractions
{
    public interface IInvoiceRepository
    {
        Task AddAsync(Invoice invoice, CancellationToken cancellationToken = default);
    }
}
