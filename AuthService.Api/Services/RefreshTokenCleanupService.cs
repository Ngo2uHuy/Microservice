using AuthService.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AuthService.Api.Services;

public sealed class RefreshTokenCleanupService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<RefreshTokenCleanupService> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromHours(1); // Run every hour

    public RefreshTokenCleanupService(IServiceProvider services, ILogger<RefreshTokenCleanupService> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("RefreshTokenCleanupService is starting.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();

                // Delete expired or revoked tokens older than 7 days
                var cutoff = DateTime.UtcNow.AddDays(-7);
                var expiredTokens = await db.RefreshTokens
                    .Where(x => (x.ExpiresAt < DateTime.UtcNow || x.RevokedAt.HasValue) && x.CreatedAt < cutoff)
                    .ToListAsync(stoppingToken);

                if (expiredTokens.Any())
                {
                    _logger.LogInformation("Cleaning up {TokenCount} expired/revoked refresh tokens.", expiredTokens.Count);
                    db.RefreshTokens.RemoveRange(expiredTokens);
                    await db.SaveChangesAsync(stoppingToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while cleaning up refresh tokens.");
            }

            await Task.Delay(_interval, stoppingToken);
        }

        _logger.LogInformation("RefreshTokenCleanupService is stopping.");
    }
}