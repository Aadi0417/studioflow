using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ParkEase.Core.DTOs;
using ParkEase.Core.Enums;
using ParkEase.Core.Interfaces;
using ParkEase.Data;

namespace ParkEase.Services;

public class ReportingService : IReportingService
{
    private readonly ParkEaseDbContext _context;

    public ReportingService(ParkEaseDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardMetricsDto> GetDashboardMetricsAsync(DateTime? specificDate = null)
    {
        DateTime targetDate = specificDate ?? DateTime.UtcNow.Date;
        DateTime startOfDay = targetDate.Date;
        DateTime endOfDay = startOfDay.AddDays(1).AddTicks(-1);

        // Slot metrics
        var allSlots = await _context.StudioRooms.ToListAsync();
        int totalCapacity = allSlots.Count;
        int maintenanceSlots = allSlots.Count(s => s.OperationalStatus == RoomStatus.Maintenance);
        int usableCapacity = totalCapacity - maintenanceSlots;

        // Active sessions & Occupied slots
        var activeSessions = await _context.StudioSessions
            .Where(s => s.SessionStatus == SessionStatus.Active)
            .ToListAsync();

        int occupiedSlots = activeSessions.Count;
        int availableSlots = usableCapacity - occupiedSlots;
        if (availableSlots < 0) availableSlots = 0;

        double occupancyRate = usableCapacity > 0
            ? Math.Round(((double)occupiedSlots / usableCapacity) * 100.0, 1)
            : 0.0;

        // Today's completed sessions
        var completedToday = await _context.StudioSessions
            .Include(s => s.Room)
            .Where(s => s.SessionStatus == SessionStatus.Completed &&
                        s.EndedAt >= startOfDay && s.EndedAt <= endOfDay)
            .ToListAsync();

        int vehiclesServedToday = completedToday.Count;

        // Today's revenue from payments
        var paymentsToday = await _context.Payments
            .Where(p => p.PaymentStatus == PaymentStatus.Paid &&
                        p.PaidAt >= startOfDay && p.PaidAt <= endOfDay)
            .ToListAsync();

        decimal revenueToday = paymentsToday.Sum(p => p.Amount);

        // Average duration
        TimeSpan averageDuration = TimeSpan.Zero;
        if (completedToday.Count > 0)
        {
            var totalTicks = completedToday
                .Where(s => s.EndedAt.HasValue)
                .Select(s => (s.EndedAt!.Value - s.StartedAt).Ticks)
                .Sum();
            averageDuration = TimeSpan.FromTicks(totalTicks / completedToday.Count);
        }

        // Most used slot
        string mostUsedSlot = "N/A";
        if (completedToday.Count > 0)
        {
            var topSlot = completedToday
                .GroupBy(s => s.Room?.RoomCode ?? "Unknown")
                .OrderByDescending(g => g.Count())
                .FirstOrDefault();
            if (topSlot != null)
            {
                mostUsedSlot = $"{topSlot.Key} ({topSlot.Count()} visits)";
            }
        }

        // Peak entry hour
        string peakHour = "N/A";
        var entriesToday = await _context.StudioSessions
            .Where(s => s.StartedAt >= startOfDay && s.StartedAt <= endOfDay)
            .ToListAsync();

        if (entriesToday.Count > 0)
        {
            var topHourGroup = entriesToday
                .GroupBy(s => s.StartedAt.Hour)
                .OrderByDescending(g => g.Count())
                .FirstOrDefault();

            if (topHourGroup != null)
            {
                peakHour = $"{topHourGroup.Key:D2}:00 - {(topHourGroup.Key + 1):D2}:00 ({topHourGroup.Count()} entries)";
            }
        }

        return new DashboardMetricsDto
        {
            TotalCapacity = totalCapacity,
            UsableCapacity = usableCapacity,
            OccupiedRooms = occupiedSlots,
            AvailableRooms = availableSlots,
            MaintenanceRooms = maintenanceSlots,
            RoomUtilizationPercentage = occupancyRate,
            ActiveSessions = occupiedSlots,
            SessionsCompletedToday = vehiclesServedToday,
            RevenueToday = revenueToday,
            AverageDurationToday = averageDuration,
            MostUsedRoom = mostUsedSlot,
            PeakHourDescription = peakHour
        };
    }

    public async Task<string> ExportTransactionsToCsvAsync(DateTime fromDate, DateTime toDate)
    {
        var payments = await _context.Payments
            .Include(p => p.Session)
                .ThenInclude(s => s!.StudioClient)
            .Include(p => p.Session)
                .ThenInclude(s => s!.Room)
            .Include(p => p.RecordedByUser)
            .Where(p => p.PaidAt >= fromDate && p.PaidAt <= toDate)
            .OrderByDescending(p => p.PaidAt)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("TransactionCode,SessionId,ClientName,StudioType,RoomCode,Amount,Method,Status,PaidAt,RecordedBy");

        foreach (var p in payments)
        {
            sb.AppendLine(string.Join(",",
                EscapeCsv(p.TransactionCode),
                p.SessionId,
                EscapeCsv(p.Session?.StudioClient?.ClientName ?? "N/A"),
                p.Session?.StudioClient?.StudioType.ToString() ?? "N/A",
                EscapeCsv(p.Session?.Room?.RoomCode ?? "N/A"),
                p.Amount.ToString("F2"),
                p.PaymentMethod,
                p.PaymentStatus,
                p.PaidAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "",
                EscapeCsv(p.RecordedByUser?.DisplayName ?? "N/A")
            ));
        }

        return sb.ToString();
    }

    public async Task<string> ExportSessionsToCsvAsync(DateTime fromDate, DateTime toDate)
    {
        var sessions = await _context.StudioSessions
            .Include(s => s.StudioClient)
            .Include(s => s.Room)
            .Include(s => s.CreatedByUser)
            .Include(s => s.ClosedByUser)
            .Where(s => s.StartedAt >= fromDate && s.StartedAt <= toDate)
            .OrderByDescending(s => s.StartedAt)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("SessionId,ClientName,StudioType,RoomCode,StartedAt,EndedAt,DurationMinutes,Status,Charge,CreatedBy,ClosedBy");

        foreach (var s in sessions)
        {
            int durationMinutes = s.EndedAt.HasValue ? (int)(s.EndedAt.Value - s.StartedAt).TotalMinutes : 0;
            sb.AppendLine(string.Join(",",
                s.SessionId,
                EscapeCsv(s.StudioClient?.ClientName ?? "N/A"),
                s.StudioClient?.StudioType.ToString() ?? "N/A",
                EscapeCsv(s.Room?.RoomCode ?? "N/A"),
                s.StartedAt.ToString("yyyy-MM-dd HH:mm:ss"),
                s.EndedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "",
                durationMinutes,
                s.SessionStatus,
                s.CalculatedCharge.ToString("F2"),
                EscapeCsv(s.CreatedByUser?.DisplayName ?? "N/A"),
                EscapeCsv(s.ClosedByUser?.DisplayName ?? "N/A")
            ));
        }

        return sb.ToString();
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
        return value;
    }
}
