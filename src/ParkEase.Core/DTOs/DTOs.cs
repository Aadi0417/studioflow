using System;
using System.Collections.Generic;
using ParkEase.Core.Enums;

namespace ParkEase.Core.DTOs;

public class LoginResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public int? UserId { get; set; }
    public string? Username { get; set; }
    public string? DisplayName { get; set; }
    public UserRole? Role { get; set; }
}

public class RoomAllocationRecommendation
{
    public bool HasAvailableRoom { get; set; }
    public int? RoomId { get; set; }
    public string? RoomCode { get; set; }
    public string? ZoneName { get; set; }
    public StudioType StudioType { get; set; }
    public string? Message { get; set; }
}

public class BillingBreakdown
{
    public int SessionId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public StudioType StudioType { get; set; }
    public string RoomCode { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public DateTime EndedAt { get; set; }
    public TimeSpan TotalDuration { get; set; }
    public int GraceMinutes { get; set; }
    public bool WithinGracePeriod { get; set; }
    public int BillableHours { get; set; }
    public decimal FirstHourRate { get; set; }
    public decimal AdditionalHourRate { get; set; }
    public decimal Subtotal { get; set; }
    public decimal? DailyCap { get; set; }
    public decimal CapDiscountApplied { get; set; }
    public decimal FinalTotal { get; set; }
    public string RateSnapshotJson { get; set; } = string.Empty;
}

public class PaymentReceiptDto
{
    public string FacilityName { get; set; } = "StudioFlow Creator Studios";
    public string TransactionCode { get; set; } = string.Empty;
    public int SessionId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public StudioType StudioType { get; set; }
    public string RoomCode { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public DateTime EndedAt { get; set; }
    public TimeSpan Duration { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public DateTime PaidAt { get; set; }
    public string OperatorName { get; set; } = string.Empty;
    public string ReceiptFooter { get; set; } = "Thanks for creating with StudioFlow.";
}

public class DashboardMetricsDto
{
    public int TotalCapacity { get; set; }
    public int UsableCapacity { get; set; }
    public int OccupiedRooms { get; set; }
    public int AvailableRooms { get; set; }
    public int MaintenanceRooms { get; set; }
    public double RoomUtilizationPercentage { get; set; }
    public int ActiveSessions { get; set; }
    public int SessionsCompletedToday { get; set; }
    public decimal RevenueToday { get; set; }
    public TimeSpan AverageDurationToday { get; set; }
    public string PeakHourDescription { get; set; } = "N/A";
    public string MostUsedRoom { get; set; } = "N/A";
}

public class FacilitySettings
{
    public string FacilityName { get; set; } = "StudioFlow Creator Studios";
    public int OccupancyAlertThresholdPercentage { get; set; } = 90;
    public string ReceiptFooter { get; set; } = "Thanks for creating with StudioFlow.";
}
