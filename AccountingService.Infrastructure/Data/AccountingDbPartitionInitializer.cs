using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace AccountingService.Infrastructure.Data;

public static class AccountingDbPartitionInitializer
{
    public static async Task EnsureAsync(AccountingDbContext dbContext, CancellationToken cancellationToken = default)
    {
        // Only create monthly partitions when the parent table is already declarative partitioned.
        // This keeps startup safe for environments still using non-partitioned tables.
        var now = DateTime.UtcNow;
        var currentMonthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var nextMonthStart = currentMonthStart.AddMonths(1);
        var followingMonthStart = currentMonthStart.AddMonths(2);
        var partitionName = $"Invoices_{currentMonthStart:yyyyMM}";
        var nextPartitionName = $"Invoices_{nextMonthStart:yyyyMM}";

        var sql = $"""
DO $$
BEGIN
    IF to_regclass('"Invoices"') IS NULL THEN
        RETURN;
    END IF;

    IF EXISTS (
        SELECT 1
        FROM pg_class c
        WHERE c.oid = '"Invoices"'::regclass
          AND c.relkind = 'p'
    ) THEN
        EXECUTE format(
            'CREATE TABLE IF NOT EXISTS %I PARTITION OF "Invoices" FOR VALUES FROM (%L) TO (%L);',
            '{partitionName}',
            '{currentMonthStart:yyyy-MM-ddTHH:mm:ssZ}',
            '{nextMonthStart:yyyy-MM-ddTHH:mm:ssZ}');

        EXECUTE format(
            'CREATE TABLE IF NOT EXISTS %I PARTITION OF "Invoices" FOR VALUES FROM (%L) TO (%L);',
            '{nextPartitionName}',
            '{nextMonthStart:yyyy-MM-ddTHH:mm:ssZ}',
            '{followingMonthStart:yyyy-MM-ddTHH:mm:ssZ}');
    END IF;
END $$;
""";

        await dbContext.Database.ExecuteSqlRawAsync(sql, cancellationToken);
    }
}
