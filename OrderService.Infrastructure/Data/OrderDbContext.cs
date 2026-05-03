using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OrderService.Domain.Entities;
using SharedKernel;
using MassTransit;
using OrderService.Application.Sagas;

namespace OrderService.Infrastructure.Data
{
    /// <summary>
    /// Database Context for OrderService using EF Core.
    /// Also implements IUnitOfWork.
    /// </summary>
    public class OrderDbContext : DbContext, IUnitOfWork
    {
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<OutboxMessage> OutboxMessages { get; set; }

        public OrderDbContext(DbContextOptions<OrderDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<Order>().HasMany(o => o.Items).WithOne().HasForeignKey(i => i.OrderId);

            modelBuilder.Entity<OutboxMessage>(b =>
            {
                b.ToTable("order_outbox");
                b.HasKey(x => x.Id);
                b.HasIndex(x => x.ProcessedAt);
                b.Property(x => x.Type).HasMaxLength(512).IsRequired();
                b.Property(x => x.PayloadJson).IsRequired();
            });

            // Saga State Mapping
            modelBuilder.Entity<OrderState>(b =>
            {
                b.ToTable("order_saga_state");
                b.HasKey(x => x.CorrelationId);
                b.Property(x => x.CurrentState).HasMaxLength(64);
            });
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            // Here we would typically dispatch Domain Events using MediatR before saving.
            // For brevity in Phase 3, we simply save to the database.
            return await base.SaveChangesAsync(cancellationToken);
        }
    }
}
