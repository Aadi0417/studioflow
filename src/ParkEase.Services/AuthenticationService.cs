using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ParkEase.Core.DTOs;
using ParkEase.Core.Entities;
using ParkEase.Core.Enums;
using ParkEase.Core.Interfaces;
using ParkEase.Data;

namespace ParkEase.Services;

public class AuthenticationService : IAuthenticationService
{
    private readonly ParkEaseDbContext _context;
    private readonly IPasswordHasher _hasher;
    private readonly IAuditLogService _auditLog;

    public User? CurrentUser { get; private set; }

    public AuthenticationService(ParkEaseDbContext context, IPasswordHasher hasher, IAuditLogService auditLog)
    {
        _context = context;
        _hasher = hasher;
        _auditLog = auditLog;
    }

    public async Task<LoginResult> LoginAsync(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            return new LoginResult { Success = false, ErrorMessage = "Username and password are required." };
        }

        string normalized = username.Trim().ToLowerInvariant();
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Username.ToLower() == normalized);

        if (user == null)
        {
            return new LoginResult { Success = false, ErrorMessage = "Invalid username or password." };
        }

        if (!user.IsActive)
        {
            return new LoginResult { Success = false, ErrorMessage = "User account has been deactivated. Please contact an Administrator." };
        }

        if (!_hasher.VerifyPassword(password, user.PasswordHash))
        {
            return new LoginResult { Success = false, ErrorMessage = "Invalid username or password." };
        }

        return await CompleteLoginAsync(user);
    }

    public async Task<LoginResult> LoginDemoAsync(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return new LoginResult { Success = false, ErrorMessage = "Choose a demo account." };
        }

        string normalized = username.Trim().ToLowerInvariant();
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Username.ToLower() == normalized);
        if (user == null || !user.IsActive)
        {
            return new LoginResult { Success = false, ErrorMessage = "Demo account is unavailable." };
        }

        return await CompleteLoginAsync(user);
    }

    private async Task<LoginResult> CompleteLoginAsync(User user)
    {

        user.LastLoginAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        CurrentUser = user;

        await _auditLog.LogAsync(user.UserId, "LOGIN_SUCCESS", "User", user.UserId, $"User {user.Username} logged in successfully.");

        return new LoginResult
        {
            Success = true,
            UserId = user.UserId,
            Username = user.Username,
            DisplayName = user.DisplayName,
            Role = user.Role
        };
    }

    public void Logout()
    {
        if (CurrentUser != null)
        {
            _auditLog.LogAsync(CurrentUser.UserId, "LOGOUT", "User", CurrentUser.UserId, $"User {CurrentUser.Username} logged out.").ConfigureAwait(false);
            CurrentUser = null;
        }
    }

    public bool IsInRole(UserRole role)
    {
        return CurrentUser != null && CurrentUser.Role == role;
    }
}
