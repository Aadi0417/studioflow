using System;
using System.Text.Json;
using ParkEase.Core.DTOs;
using ParkEase.Core.Entities;
using ParkEase.Core.Enums;
using ParkEase.Core.Interfaces;

namespace ParkEase.Services;

public class BillingService : IBillingService
{
    public BillingBreakdown CalculateCharge(StudioSession session, StudioRate rate, DateTime exitAt)
    {
        if (session == null) throw new ArgumentNullException(nameof(session));
        if (rate == null) throw new ArgumentNullException(nameof(rate));

        if (exitAt < session.StartedAt)
        {
            throw new InvalidOperationException("Session end time cannot be earlier than its start time.");
        }

        var duration = exitAt - session.StartedAt;
        var totalMinutes = (int)Math.Ceiling(duration.TotalMinutes);

        var breakdown = new BillingBreakdown
        {
            SessionId = session.SessionId,
            ClientName = session.StudioClient?.ClientName ?? "UNKNOWN",
            StudioType = session.StudioClient?.StudioType ?? rate.StudioType,
            RoomCode = session.Room?.RoomCode ?? "UNKNOWN",
            StartedAt = session.StartedAt,
            EndedAt = exitAt,
            TotalDuration = duration,
            GraceMinutes = rate.GraceMinutes,
            FirstHourRate = rate.FirstHourRate,
            AdditionalHourRate = rate.AdditionalHourRate,
            DailyCap = rate.DailyMaximum
        };

        // Grace period rule: if parked duration is within grace minutes, total charge is zero
        if (totalMinutes <= rate.GraceMinutes)
        {
            breakdown.WithinGracePeriod = true;
            breakdown.BillableHours = 0;
            breakdown.Subtotal = 0m;
            breakdown.CapDiscountApplied = 0m;
            breakdown.FinalTotal = 0m;
            breakdown.RateSnapshotJson = JsonSerializer.Serialize(new
            {
                rate.RateId,
                rate.StudioType,
                rate.FirstHourRate,
                rate.AdditionalHourRate,
                rate.GraceMinutes,
                rate.DailyMaximum,
                Policy = "Grace Period Waived"
            });
            return breakdown;
        }

        breakdown.WithinGracePeriod = false;

        // Billable hours calculation under StartedHour policy
        // 1 minute to 60 minutes = 1 billable hour
        // 61 minutes to 120 minutes = 2 billable hours
        int billableHours = (int)Math.Ceiling(duration.TotalMinutes / 60.0);
        if (billableHours < 1) billableHours = 1;

        breakdown.BillableHours = billableHours;

        // Charge breakdown: first hour rate + (billableHours - 1) * additionalHourRate
        decimal subtotal = rate.FirstHourRate;
        if (billableHours > 1)
        {
            subtotal += (billableHours - 1) * rate.AdditionalHourRate;
        }

        breakdown.Subtotal = subtotal;

        // Daily maximum cap handling
        decimal finalTotal = subtotal;
        decimal capDiscount = 0m;

        if (rate.DailyMaximum.HasValue && rate.DailyMaximum.Value > 0)
        {
            // Calculate days span
            int days = (int)Math.Ceiling(duration.TotalDays);
            if (days < 1) days = 1;
            decimal maxAllowed = rate.DailyMaximum.Value * days;

            if (subtotal > maxAllowed)
            {
                capDiscount = subtotal - maxAllowed;
                finalTotal = maxAllowed;
            }
        }

        breakdown.CapDiscountApplied = capDiscount;
        breakdown.FinalTotal = finalTotal;

        breakdown.RateSnapshotJson = JsonSerializer.Serialize(new
        {
            rate.RateId,
            rate.StudioType,
            rate.FirstHourRate,
            rate.AdditionalHourRate,
            rate.GraceMinutes,
            rate.DailyMaximum,
            rate.PartialHourPolicy,
            breakdown.BillableHours,
            breakdown.Subtotal,
            breakdown.FinalTotal
        });

        return breakdown;
    }
}
