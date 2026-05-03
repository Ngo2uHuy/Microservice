using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using AccountingService.Domain.Entities;
using SharedKernel;

namespace AccountingService.Infrastructure.Data
{
    public class AccountingDbContext : DbContext, IUnitOfWork
    {
        public DbSet<Invoice> Invoices { get; set; } = null!;

        public AccountingDbContext(DbContextOptions<AccountingDbContext> options) : base(options)
        {
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return base.SaveChangesAsync(cancellationToken);
        }
    }
}
