using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace OrderService.Infrastructure.Data;

public static class OrderDbPartitionInitializer
{
    public static async Task EnsureAsync(OrderDbContext dbContext, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var currentMonthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var nextMonthStart = currentMonthStart.AddMonths(1);
        var followingMonthStart = currentMonthStart.AddMonths(2);

        var orderPartitionName = $"Orders_{currentMonthStart:yyyyMM}";
        var nextOrderPartitionName = $"Orders_{nextMonthStart:yyyyMM}";

        var outboxPartitionName = $"order_outbox_{currentMonthStart:yyyyMM}";
        var nextOutboxPartitionName = $"order_outbox_{nextMonthStart:yyyyMM}";

        var sql = $"""
DO $$
BEGIN
    IF to_regclass('"Orders"') IS NOT NULL
       AND EXISTS (SELECT 1 FROM pg_class c WHERE c.oid = '"Orders"'::regclass AND c.relkind = 'p') THEN
        EXECUTE format(
            'CREATE TABLE IF NOT EXISTS %I PARTITION OF "Orders" FOR VALUES FROM (%L) TO (%L);',
            '{orderPartitionName}',
            '{currentMonthStart:yyyy-MM-ddTHH:mm:ssZ}',
            '{nextMonthStart:yyyy-MM-ddTHH:mm:ssZ}');

        EXECUTE format(
            'CREATE TABLE IF NOT EXISTS %I PARTITION OF "Orders" FOR VALUES FROM (%L) TO (%L);',
            '{nextOrderPartitionName}',
            '{nextMonthStart:yyyy-MM-ddTHH:mm:ssZ}',
            '{followingMonthStart:yyyy-MM-ddTHH:mm:ssZ}');
    END IF;

    IF to_regclass('order_outbox') IS NOT NULL
       AND EXISTS (SELECT 1 FROM pg_class c WHERE c.oid = 'order_outbox'::regclass AND c.relkind = 'p') THEN
        EXECUTE format(
            'CREATE TABLE IF NOT EXISTS %I PARTITION OF order_outbox FOR VALUES FROM (%L) TO (%L);',
            '{outboxPartitionName}',
            '{currentMonthStart:yyyy-MM-ddTHH:mm:ssZ}',
            '{nextMonthStart:yyyy-MM-ddTHH:mm:ssZ}');

        EXECUTE format(
            'CREATE TABLE IF NOT EXISTS %I PARTITION OF order_outbox FOR VALUES FROM (%L) TO (%L);',
            '{nextOutboxPartitionName}',
            '{nextMonthStart:yyyy-MM-ddTHH:mm:ssZ}',
            '{followingMonthStart:yyyy-MM-ddTHH:mm:ssZ}');
    END IF;
END $$;
""";

        await dbContext.Database.ExecuteSqlRawAsync(sql, cancellationToken);
    }
}
