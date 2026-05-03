using AuthService.Api.Data;
using AuthService.Api.Entities;
using AuthService.Api.Models;
using AuthService.Api.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using OpenTelemetry.Resources;
using OpenTelemetry.Metrics;
using SharedKernel.Health;
using SharedKernel.Logging;
using Serilog;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog(SerilogExtensions.ConfigureLogger);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Register Health Checks
builder.Services.AddStandardHealthChecks(builder.Configuration);

builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));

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

builder.Services.AddDbContext<AuthDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<TokenService>();

// Register cleanup service
builder.Services.AddHostedService<RefreshTokenCleanupService>();

// OpenTelemetry (Tracing + Metrics)
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddAttributes(new[] { new KeyValuePair<string, object>("service.name", "AuthService") }))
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

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
    await db.Database.MigrateAsync();

    // Optional seed user for dev/local via env vars:
    // Auth__Seed__Username, Auth__Seed__Password, Auth__Seed__Role
    var cfg = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    var seedUser = cfg["Auth:Seed:Username"];
    var seedPass = cfg["Auth:Seed:Password"];
    if (!string.IsNullOrWhiteSpace(seedUser) && !string.IsNullOrWhiteSpace(seedPass))
    {
        var exists = await db.Users.AnyAsync(x => x.Username == seedUser);
        if (!exists)
        {
            var role = cfg["Auth:Seed:Role"] ?? "Admin";
            var user = new AuthUser { Username = seedUser.Trim(), Role = role.Trim() };
            var hasher = new Microsoft.AspNetCore.Identity.PasswordHasher<AuthUser>();
            user.PasswordHash = hasher.HashPassword(user, seedPass);
            db.Users.Add(user);
            await db.SaveChangesAsync();
        }
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapStandardHealthChecks();
app.MapControllers();
app.Run();
