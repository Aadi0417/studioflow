using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ParkEase.Core.DTOs;
using ParkEase.Core.Entities;
using ParkEase.Core.Enums;

namespace ParkEase.Core.Interfaces;

public interface IPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string passwordHash);
}

public interface IAuthenticationService
{
    User? CurrentUser { get; }
    Task<LoginResult> LoginAsync(string username, string password);
    Task<LoginResult> LoginDemoAsync(string username);
    void Logout();
    bool IsInRole(UserRole role);
}

public interface IStudioRoomAllocationService
{
    Task<RoomAllocationRecommendation> RecommendRoomAsync(StudioType vehicleType);
}

public interface IBillingService
{
    BillingBreakdown CalculateCharge(StudioSession session, StudioRate rate, DateTime exitAt);
}

public interface IStudioSessionService
{
    Task<StudioSession> StartSessionAsync(string registrationNumber, StudioType vehicleType, int? preferredSlotId, int operatorUserId, string? notes = null);
    Task<BillingBreakdown> PrepareSessionBillingAsync(string registrationOrSessionId);
    Task<PaymentReceiptDto> CompleteSessionAndPayAsync(int sessionId, decimal amount, PaymentMethod method, int operatorUserId, string? notes = null);
    Task<List<StudioSession>> GetActiveSessionsAsync(string? filterRegistration = null);
}

public interface IAuditLogService
{
    Task LogAsync(int? userId, string action, string entityType, int? entityId, string summary, string? beforeAfterJson = null);
}

public interface IReportingService
{
    Task<DashboardMetricsDto> GetDashboardMetricsAsync(DateTime? specificDate = null);
    Task<string> ExportTransactionsToCsvAsync(DateTime fromDate, DateTime toDate);
    Task<string> ExportSessionsToCsvAsync(DateTime fromDate, DateTime toDate);
}
