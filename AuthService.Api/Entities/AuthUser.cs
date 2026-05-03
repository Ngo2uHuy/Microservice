using System;
using System.Collections.Generic;

namespace AuthService.Api.Entities;

public sealed class AuthUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "User";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Production hardening: lockout
    public int FailedLoginAttempts { get; set; } = 0;
    public DateTime? LockoutEnd { get; set; }
    public DateTime? LastFailedLogin { get; set; }

    public List<RefreshToken> RefreshTokens { get; set; } = new();
}

