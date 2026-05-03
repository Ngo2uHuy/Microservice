using System.Threading;
using System.Threading.Tasks;
using AccountingService.Application.Abstractions;
using AccountingService.Domain.Entities;

namespace AccountingService.Infrastructure.Data
{
    public class InvoiceRepository : IInvoiceRepository
    {
        private readonly AccountingDbContext _dbContext;

        public InvoiceRepository(AccountingDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task AddAsync(Invoice invoice, CancellationToken cancellationToken = default)
        {
            await _dbContext.Invoices.AddAsync(invoice, cancellationToken);
        }
    }
}
