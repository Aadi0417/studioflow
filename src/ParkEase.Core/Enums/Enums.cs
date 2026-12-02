namespace ParkEase.Core.Enums;

public enum UserRole
{
    Operator = 1,
    Administrator = 2
}

public enum StudioType
{
    Podcast = 1,
    Audio = 2,
    Video = 3
}

public enum RoomStatus
{
    Available = 1,
    Occupied = 2,
    Maintenance = 3
}

public enum SessionStatus
{
    Active = 1,
    Completed = 2,
    Cancelled = 3
}

public enum PaymentMethod
{
    Cash = 1,
    UPI = 2,
    Card = 3
}

public enum PaymentStatus
{
    Paid = 1,
    Voided = 2,
    Failed = 3
}

public enum PartialHourPolicy
{
    StartedHour = 1,
    ProRata = 2
}
