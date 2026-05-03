using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using HealthChecks.UI.Client;

namespace SharedKernel.Health;

public static class HealthCheckExtensions
{
    public static IHealthChecksBuilder AddStandardHealthChecks(this IServiceCollection services, IConfiguration configuration)
    {
        var hb = services.AddHealthChecks();

        // 1. PostgreSQL Health Check
        var pgConn = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrEmpty(pgConn))
        {
            hb.AddNpgSql(pgConn, name: "PostgreSQL", tags: new[] { "db", "sql" });
        }

        // 2. Redis Health Check
        var redisConn = configuration.GetConnectionString("RedisConnection");
        if (!string.IsNullOrEmpty(redisConn))
        {
            hb.AddRedis(redisConn, name: "Redis", tags: new[] { "cache", "redis" });
        }

        // 3. Elasticsearch Health Check (If used)
        var elasticUrl = configuration["Elasticsearch:Url"] ?? configuration["ElasticConfiguration:Uri"];
        if (!string.IsNullOrEmpty(elasticUrl) && Uri.TryCreate(elasticUrl, UriKind.Absolute, out var elasticUri))
        {
            hb.AddUrlGroup(elasticUri, name: "Elasticsearch", tags: new[] { "search", "indexing" });
        }

        return hb;
    }

    public static IEndpointConventionBuilder MapStandardHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapHealthChecks("/health", new HealthCheckOptions
        {
            Predicate = _ => true,
            ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
        });
    }
}
