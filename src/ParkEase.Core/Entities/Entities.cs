using System;
using ParkEase.Core.Enums;

namespace ParkEase.Core.Entities;

public class User
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
}

public class StudioRoom
{
    public int RoomId { get; set; }
    public string RoomCode { get; set; } = string.Empty;
    public string ZoneName { get; set; } = string.Empty;
    public StudioType StudioType { get; set; }
    public RoomStatus OperationalStatus { get; set; } = RoomStatus.Available;
    public int DisplayOrder { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class StudioClient
{
    public int ClientId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public StudioType StudioType { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class StudioSession
{
    public int SessionId { get; set; }
    public int ClientId { get; set; }
    public StudioClient? StudioClient { get; set; }

    public int RoomId { get; set; }
    public StudioRoom? Room { get; set; }

    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }

    public SessionStatus SessionStatus { get; set; } = SessionStatus.Active;

    public string? RateSnapshot { get; set; }
    public decimal CalculatedCharge { get; set; }

    public int CreatedByUserId { get; set; }
    public User? CreatedByUser { get; set; }

    public int? ClosedByUserId { get; set; }
    public User? ClosedByUser { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class StudioRate
{
    public int RateId { get; set; }
    public StudioType StudioType { get; set; }
    public decimal FirstHourRate { get; set; }
    public decimal AdditionalHourRate { get; set; }
    public int GraceMinutes { get; set; }
    public decimal? DailyMaximum { get; set; }
    public PartialHourPolicy PartialHourPolicy { get; set; } = PartialHourPolicy.StartedHour;
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;

    public int CreatedByUserId { get; set; }
    public User? CreatedByUser { get; set; }
}

public class Payment
{
    public int PaymentId { get; set; }
    public string TransactionCode { get; set; } = string.Empty;

    public int SessionId { get; set; }
    public StudioSession? Session { get; set; }

    public decimal Amount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Paid;
    public DateTime? PaidAt { get; set; }

    public int RecordedByUserId { get; set; }
    public User? RecordedByUser { get; set; }

    public string? Notes { get; set; }
}

public class AuditLog
{
    public int AuditLogId { get; set; }
    public int? UserId { get; set; }
    public User? User { get; set; }

    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public int? EntityId { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    public string Summary { get; set; } = string.Empty;
    public string? BeforeAfterJson { get; set; }
}
