using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ParkEase.Core.DTOs;
using ParkEase.Core.Entities;
using ParkEase.Core.Enums;
using ParkEase.Core.Interfaces;
using ParkEase.Data;

namespace ParkEase.Services;

public class StudioSessionService : IStudioSessionService
{
    private readonly ParkEaseDbContext _context;
    private readonly IStudioRoomAllocationService _allocationService;
    private readonly IBillingService _billingService;
    private readonly IAuditLogService _auditLog;

    public StudioSessionService(
        ParkEaseDbContext context,
        IStudioRoomAllocationService allocationService,
        IBillingService billingService,
        IAuditLogService auditLog)
    {
        _context = context;
        _allocationService = allocationService;
        _billingService = billingService;
        _auditLog = auditLog;
    }

    public static string NormalizeClientName(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        return Regex.Replace(input.Trim(), @"\s+", " ");
    }

    public async Task<StudioSession> StartSessionAsync(
        string registrationNumber,
        StudioType vehicleType,
        int? preferredSlotId,
        int operatorUserId,
        string? notes = null)
    {
        string normalizedReg = NormalizeClientName(registrationNumber);
        if (string.IsNullOrWhiteSpace(normalizedReg) || normalizedReg.Length < 3)
        {
            throw new ArgumentException("Creator or team name must contain at least three characters.");
        }

        // BR-01: Check if vehicle already has an active session
        var existingActive = await _context.StudioSessions
            .Include(s => s.StudioClient)
            .Include(s => s.Room)
            .FirstOrDefaultAsync(s => s.SessionStatus == SessionStatus.Active &&
                                      s.StudioClient!.ClientName.ToUpper() == normalizedReg.ToUpper());

        if (existingActive != null)
        {
            throw new InvalidOperationException($"{normalizedReg} already has an active studio session in room {existingActive.Room?.RoomCode}.");
        }

        // Slot selection & verification
        StudioRoom? selectedSlot = null;
        if (preferredSlotId.HasValue)
        {
            selectedSlot = await _context.StudioRooms.FindAsync(preferredSlotId.Value);
            if (selectedSlot == null)
            {
                throw new InvalidOperationException("The selected studio room does not exist.");
            }

            // BR-04: Check vehicle type compatibility
            if (selectedSlot.StudioType != vehicleType)
            {
                throw new InvalidOperationException($"Room {selectedSlot.RoomCode} is designated for {selectedSlot.StudioType}, not {vehicleType}.");
            }

            // BR-05: Maintenance check
            if (selectedSlot.OperationalStatus != RoomStatus.Available)
            {
                throw new InvalidOperationException($"Room {selectedSlot.RoomCode} is currently {selectedSlot.OperationalStatus} and cannot be assigned.");
            }

            // BR-03: Slot active session check
            bool isOccupied = await _context.StudioSessions.AnyAsync(s => s.RoomId == selectedSlot.RoomId && s.SessionStatus == SessionStatus.Active);
            if (isOccupied)
            {
                throw new InvalidOperationException($"Room {selectedSlot.RoomCode} already has an active session.");
            }
        }
        else
        {
            var recommendation = await _allocationService.RecommendRoomAsync(vehicleType);
            if (!recommendation.HasAvailableRoom || !recommendation.RoomId.HasValue)
            {
                throw new InvalidOperationException(recommendation.Message ?? "No compatible studio rooms are available.");
            }
            selectedSlot = await _context.StudioRooms.FindAsync(recommendation.RoomId.Value);
        }

        if (selectedSlot == null)
        {
            throw new InvalidOperationException("Unable to assign a studio room.");
        }

        // Find or create StudioClient
        var vehicle = await _context.StudioClients.FirstOrDefaultAsync(v => v.ClientName.ToUpper() == normalizedReg.ToUpper());
        if (vehicle == null)
        {
            vehicle = new StudioClient
            {
                ClientName = normalizedReg,
                StudioType = vehicleType,
                Notes = notes,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _context.StudioClients.Add(vehicle);
            await _context.SaveChangesAsync();
        }
        else
        {
            // Update vehicle type if user changed it
            vehicle.StudioType = vehicleType;
            vehicle.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        // Create StudioSession
        var session = new StudioSession
        {
            ClientId = vehicle.ClientId,
            RoomId = selectedSlot.RoomId,
            StartedAt = DateTime.UtcNow,
            SessionStatus = SessionStatus.Active,
            CreatedByUserId = operatorUserId,
            CreatedAt = DateTime.UtcNow
        };

        _context.StudioSessions.Add(session);
        await _context.SaveChangesAsync();

        await _auditLog.LogAsync(
            operatorUserId,
            "SESSION_START",
            "StudioSession",
            session.SessionId,
            $"{normalizedReg} started a {vehicleType} session in room {selectedSlot.RoomCode}.");

        return await _context.StudioSessions
            .Include(s => s.StudioClient)
            .Include(s => s.Room)
            .Include(s => s.CreatedByUser)
            .FirstAsync(s => s.SessionId == session.SessionId);
    }

    public async Task<BillingBreakdown> PrepareSessionBillingAsync(string registrationOrSessionId)
    {
        StudioSession? session = null;
        if (int.TryParse(registrationOrSessionId, out int sessionId))
        {
            session = await _context.StudioSessions
                .Include(s => s.StudioClient)
                .Include(s => s.Room)
                .FirstOrDefaultAsync(s => s.SessionId == sessionId && s.SessionStatus == SessionStatus.Active);
        }

        if (session == null)
        {
            string normalized = NormalizeClientName(registrationOrSessionId);
            session = await _context.StudioSessions
                .Include(s => s.StudioClient)
                .Include(s => s.Room)
                .FirstOrDefaultAsync(s => s.StudioClient!.ClientName == normalized && s.SessionStatus == SessionStatus.Active);
        }

        if (session == null)
        {
            throw new InvalidOperationException($"No active studio session found for '{registrationOrSessionId}'.");
        }

        // Get applicable rate
        var rate = await _context.StudioRates
            .Where(r => r.StudioType == session.StudioClient!.StudioType && r.IsActive)
            .OrderByDescending(r => r.EffectiveFrom)
            .FirstOrDefaultAsync();

        if (rate == null)
        {
            throw new InvalidOperationException($"No active studio rate is configured for {session.StudioClient!.StudioType}.");
        }

        return _billingService.CalculateCharge(session, rate, DateTime.UtcNow);
    }

    public async Task<PaymentReceiptDto> CompleteSessionAndPayAsync(
        int sessionId,
        decimal amount,
        PaymentMethod method,
        int operatorUserId,
        string? notes = null)
    {
        var session = await _context.StudioSessions
            .Include(s => s.StudioClient)
            .Include(s => s.Room)
            .FirstOrDefaultAsync(s => s.SessionId == sessionId);

        if (session == null)
        {
            throw new InvalidOperationException($"Session ID {sessionId} not found.");
        }

        // BR-07: Completed session cannot be billed/exited again
        if (session.SessionStatus == SessionStatus.Completed)
        {
            throw new InvalidOperationException($"Session {sessionId} is already closed and paid (BR-07).");
        }

        DateTime exitAt = DateTime.UtcNow;
        if (exitAt < session.StartedAt) exitAt = session.StartedAt;

        var rate = await _context.StudioRates
            .Where(r => r.StudioType == session.StudioClient!.StudioType && r.IsActive)
            .OrderByDescending(r => r.EffectiveFrom)
            .FirstOrDefaultAsync();

        var breakdown = rate != null
            ? _billingService.CalculateCharge(session, rate, exitAt)
            : new BillingBreakdown { FinalTotal = amount, TotalDuration = exitAt - session.StartedAt };

        // Save session update
        session.EndedAt = exitAt;
        session.SessionStatus = SessionStatus.Completed;
        session.CalculatedCharge = breakdown.FinalTotal;
        session.RateSnapshot = breakdown.RateSnapshotJson;
        session.ClosedByUserId = operatorUserId;

        // Generate unique transaction code
        string txnCode = $"TXN-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..4].ToUpper()}";

        var payment = new Payment
        {
            TransactionCode = txnCode,
            SessionId = session.SessionId,
            Amount = breakdown.FinalTotal,
            PaymentMethod = method,
            PaymentStatus = PaymentStatus.Paid,
            PaidAt = DateTime.UtcNow,
            RecordedByUserId = operatorUserId,
            Notes = notes
        };

        _context.Payments.Add(payment);
        await _context.SaveChangesAsync();

        var operatorUser = await _context.Users.FindAsync(operatorUserId);

        await _auditLog.LogAsync(
            operatorUserId,
            "SESSION_SETTLEMENT",
            "StudioSession",
            session.SessionId,
            $"StudioClient {session.StudioClient!.ClientName} completed exit. Payment ₹{breakdown.FinalTotal:F2} via {method} recorded (Txn: {txnCode}).");

        return new PaymentReceiptDto
        {
            FacilityName = "StudioFlow Creator Studios",
            TransactionCode = txnCode,
            SessionId = session.SessionId,
            ClientName = session.StudioClient.ClientName,
            StudioType = session.StudioClient.StudioType,
            RoomCode = session.Room?.RoomCode ?? "N/A",
            StartedAt = session.StartedAt,
            EndedAt = exitAt,
            Duration = exitAt - session.StartedAt,
            Amount = breakdown.FinalTotal,
            PaymentMethod = method,
            PaidAt = payment.PaidAt.Value,
            OperatorName = operatorUser?.DisplayName ?? "Operator",
            ReceiptFooter = "Thanks for creating with StudioFlow."
        };
    }

    public async Task<List<StudioSession>> GetActiveSessionsAsync(string? filterRegistration = null)
    {
        var query = _context.StudioSessions
            .Include(s => s.StudioClient)
            .Include(s => s.Room)
            .Include(s => s.CreatedByUser)
            .Where(s => s.SessionStatus == SessionStatus.Active);

        if (!string.IsNullOrWhiteSpace(filterRegistration))
        {
            string normalized = NormalizeClientName(filterRegistration);
            query = query.Where(s => s.StudioClient!.ClientName.Contains(normalized));
        }

        return await query.OrderByDescending(s => s.StartedAt).ToListAsync();
    }
}
