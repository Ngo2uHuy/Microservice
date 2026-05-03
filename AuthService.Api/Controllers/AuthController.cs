using AuthService.Api.Data;
using AuthService.Api.Entities;
using AuthService.Api.Models;
using AuthService.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AuthService.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthDbContext _db;
    private readonly TokenService _tokens;
    private readonly PasswordHasher<AuthUser> _hasher;
    private readonly JwtSettings _jwt;
    private readonly ILogger<AuthController> _logger;

    public AuthController(AuthDbContext db, TokenService tokens, IOptions<JwtSettings> jwtOptions, ILogger<AuthController> logger)
    {
        _db = db;
        _tokens = tokens;
        _hasher = new PasswordHasher<AuthUser>();
        _jwt = jwtOptions.Value;
        _logger = logger;
    }

    public sealed class LoginRequest
    {
        public string Username { get; init; } = string.Empty;
        public string Password { get; init; } = string.Empty;
    }

    public sealed class RefreshRequest
    {
        public string RefreshToken { get; init; } = string.Empty;
    }

    public sealed class RegisterRequest
    {
        public string Username { get; init; } = string.Empty;
        public string Password { get; init; } = string.Empty;
        public string Role { get; init; } = "User";
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var username = request.Username.Trim();
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(request.Password))
            return Unauthorized(new { message = "Invalid credentials" });

        var user = await _db.Users.FirstOrDefaultAsync(x => x.Username == username, ct);
        if (user is null)
            return Unauthorized(new { message = "Invalid credentials" });

        // Check lockout
        if (user.LockoutEnd.HasValue && user.LockoutEnd > DateTime.UtcNow)
            return Unauthorized(new { message = "Account locked due to too many failed attempts" });

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            // Increment failed attempts
            user.FailedLoginAttempts++;
            user.LastFailedLogin = DateTime.UtcNow;

            // Lockout after 5 attempts for 15 minutes
            if (user.FailedLoginAttempts >= 5)
            {
                user.LockoutEnd = DateTime.UtcNow.AddMinutes(15);
                _logger.LogWarning("User {Username} locked out until {LockoutEnd} due to multiple failed attempts.", user.Username, user.LockoutEnd);
            }
            else
            {
                _logger.LogInformation("Failed login attempt {AttemptCount} for user {Username}.", user.FailedLoginAttempts, user.Username);
            }

            await _db.SaveChangesAsync(ct);
            return Unauthorized(new { message = "Invalid credentials" });
        }

        // Reset on successful login
        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.LastFailedLogin = null;

        var (accessToken, expiresAt) = _tokens.CreateAccessToken(user);
        var refreshToken = _tokens.CreateRefreshToken();
        var refreshHash = TokenService.HashRefreshToken(refreshToken);

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            ExpiresAt = DateTime.UtcNow.AddDays(_jwt.RefreshTokenDays)
        });

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            token = accessToken,
            expiration = expiresAt,
            refreshToken
        });
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return Unauthorized(new { message = "Invalid refresh token" });

        var hash = TokenService.HashRefreshToken(request.RefreshToken);
        var stored = await _db.RefreshTokens
            .Include(x => x.User)
            .FirstOrDefaultAsync(x => x.TokenHash == hash, ct);

        if (stored?.User is null || !stored.IsActive)
            return Unauthorized(new { message = "Invalid refresh token" });

        // rotate token
        stored.RevokedAt = DateTime.UtcNow;

        var (accessToken, expiresAt) = _tokens.CreateAccessToken(stored.User);
        var newRefresh = _tokens.CreateRefreshToken();
        var newHash = TokenService.HashRefreshToken(newRefresh);

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = stored.User.Id,
            TokenHash = newHash,
            ExpiresAt = DateTime.UtcNow.AddDays(_jwt.RefreshTokenDays)
        });

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            token = accessToken,
            expiration = expiresAt,
            refreshToken = newRefresh
        });
    }

    [HttpPost("revoke")]
    [AllowAnonymous]
    public async Task<IActionResult> Revoke([FromBody] RefreshRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return BadRequest(new { message = "Token required" });

        var hash = TokenService.HashRefreshToken(request.RefreshToken);
        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash, ct);

        if (stored != null && stored.IsActive)
        {
            stored.RevokedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
        }

        return Ok(new { message = "Token revoked" });
    }

    [HttpPost("revoke-all")]
    [Authorize]
    public async Task<IActionResult> RevokeAllRefreshTokens(CancellationToken ct)
    {
        var userIdClaim = User.FindFirst("sub")?.Value ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var tokens = await _db.RefreshTokens
            .Where(x => x.UserId == userId && x.IsActive)
            .ToListAsync(ct);

        foreach (var token in tokens)
        {
            token.RevokedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(ct);

        return Ok(new { message = "All refresh tokens revoked" });
    }
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, [FromServices] IConfiguration cfg, CancellationToken ct)
    {
        var allow = cfg.GetValue<bool>("Auth:AllowPublicRegistration");
        if (!allow) return Forbid();

        var username = request.Username.Trim();
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { message = "Username/password required" });

        var exists = await _db.Users.AnyAsync(x => x.Username == username, ct);
        if (exists) return Conflict(new { message = "Username already exists" });

        var user = new AuthUser
        {
            Username = username,
            Role = string.IsNullOrWhiteSpace(request.Role) ? "User" : request.Role.Trim()
        };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        return Ok(new { message = "Registered" });
    }
}

