using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Resources;
using OpenTelemetry.Metrics;
using Serilog;
using SharedKernel.Logging;
using SharedKernel.Health;
using SharedKernel.Resilience;
using System.Threading.RateLimiting;
using Yarp.ReverseProxy.Transforms;
using Polly;

var builder = WebApplication.CreateBuilder(args);

// Serilog (Gateway logging)
builder.Host.UseSerilog(SerilogExtensions.ConfigureLogger);

// Controllers (aggregation/health/etc.); auth is routed to AuthService
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Correlation id (trace/log stitching)
builder.Services.AddHttpContextAccessor();

// [Pattern] Gateway Authentication Configuration
var jwtKey = builder.Configuration["JwtSettings:Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
{
    throw new InvalidOperationException("Missing JwtSettings:Key. Provide via env var JwtSettings__Key.");
}
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
            ValidAudience = builder.Configuration["JwtSettings:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

// Rate limiting (Gateway cross-cutting concern)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var user = context.User?.Identity?.IsAuthenticated == true
            ? context.User.FindFirstValue(ClaimTypes.Name) ?? context.User.FindFirstValue("sub") ?? "user"
            : "anonymous";

        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown-ip";
        var partitionKey = $"{user}:{ip}";

        return RateLimitPartition.GetTokenBucketLimiter(
            partitionKey,
            _ => new TokenBucketRateLimiterOptions
            {
                TokenLimit = 60,
                TokensPerPeriod = 60,
                ReplenishmentPeriod = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
});

// Configure CORS for Frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", builder => builder.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

// OpenTelemetry (Tracing + Metrics)
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddAttributes(new[] { new KeyValuePair<string, object>("service.name", "ApiGateway") }))
    .WithMetrics(metrics =>
    {
        metrics
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation();

        var otlp = builder.Configuration["OpenTelemetry:OtlpEndpoint"];
        if (!string.IsNullOrWhiteSpace(otlp))
        {
            metrics.AddOtlpExporter(o => o.Endpoint = new Uri(otlp));
        }
    });

// Register Health Checks
builder.Services.AddStandardHealthChecks(builder.Configuration);

// Register Health UI
builder.Services.AddHealthChecksUI(setup =>
{
    setup.AddHealthCheckEndpoint("API Gateway", "/health");

    var downstreamHealthChecks = builder.Configuration.GetSection("HealthChecksUI:Endpoints").GetChildren();
    foreach (var endpoint in downstreamHealthChecks)
    {
        var name = endpoint["Name"];
        var url = endpoint["Url"];
        if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(url))
        {
            setup.AddHealthCheckEndpoint(name, url);
        }
    }
})
.AddInMemoryStorage();

// Aggregation (Gateway can optionally aggregate APIs)
builder.Services.AddHttpClient("gateway-aggregate")
    .AddPolicyHandler(PollyPolicies.GetRetryPolicy())
    .AddPolicyHandler(PollyPolicies.GetCircuitBreakerPolicy())
    .AddPolicyHandler(PollyPolicies.GetTimeoutPolicy());

// Add YARP services to the container 
// [Pattern] API Gateway Route/Proxy
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddTransforms(builderContext =>
    {
        // Forward correlation id to downstream services
        builderContext.AddRequestTransform(context =>
        {
            if (context.HttpContext.Request.Headers.TryGetValue("X-Correlation-ID", out var cid) && !string.IsNullOrWhiteSpace(cid))
            {
                context.ProxyRequest.Headers.Remove("X-Correlation-ID");
                context.ProxyRequest.Headers.TryAddWithoutValidation("X-Correlation-ID", cid.ToString());
            }
            return ValueTask.CompletedTask;
        });
    });

var app = builder.Build();

// Ensure correlation id exists for every request
app.Use(async (context, next) =>
{
    var headerName = "X-Correlation-ID";
    var cid = context.Request.Headers.TryGetValue(headerName, out var existing) && !string.IsNullOrWhiteSpace(existing)
        ? existing.ToString()
        : Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");

    context.Request.Headers[headerName] = cid;
    context.Response.Headers[headerName] = cid;
    await next();
});

app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "API Gateway (Aggregate)");
        c.SwaggerEndpoint("/auth/swagger/v1/swagger.json", "Auth Service");
        c.SwaggerEndpoint("/order/swagger/v1/swagger.json", "Order Service");
        c.SwaggerEndpoint("/inventory/swagger/v1/swagger.json", "Inventory Service");
        c.SwaggerEndpoint("/accounting/swagger/v1/swagger.json", "Accounting Service");
        c.SwaggerEndpoint("/notification/swagger/v1/swagger.json", "Notification Service");
        c.RoutePrefix = "swagger"; // Standard swagger UI path
    });
}
app.UseCors("AllowAll");

app.UseRateLimiter();

// Use Authentication & Authorization Middleware
app.UseAuthentication();
app.UseAuthorization();

// Map default AuthController
app.MapControllers();

// Map Health Checks
app.MapStandardHealthChecks();
app.MapHealthChecksUI(setup =>
{
    setup.UIPath = "/health-ui";
});

// Map the reverse proxy routes
app.MapReverseProxy();

app.Run();
