using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ParkEase.Core.Entities;
using ParkEase.Core.Enums;

namespace ParkEase.Data;

public static class DbInitializer
{
    public static string HashPassword(string password)
    {
        byte[] salt = Encoding.UTF8.GetBytes("StudioFlowSalt_2026_SecureHashKey");
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password), salt, iterations: 10000,
            hashAlgorithm: HashAlgorithmName.SHA256, outputLength: 32);
        return Convert.ToBase64String(hash);
    }

    public static async Task SeedAsync(ParkEaseDbContext context)
    {
        await context.Database.EnsureCreatedAsync();

        if (!await context.Users.AnyAsync())
        {
            context.Users.AddRange(
                new User { Username = "admin", PasswordHash = HashPassword("Admin@123"), DisplayName = "Studio Manager", Role = UserRole.Administrator },
                new User { Username = "operator", PasswordHash = HashPassword("Operator@123"), DisplayName = "Studio Host", Role = UserRole.Operator });
            await context.SaveChangesAsync();
        }

        var admin = await context.Users.FirstAsync(u => u.Role == UserRole.Administrator);
        if (!await context.StudioRates.AnyAsync())
        {
            context.StudioRates.AddRange(
                CreateRate(StudioType.Podcast, 900m, 450m, 5000m, admin.UserId),
                CreateRate(StudioType.Audio, 1200m, 600m, 7000m, admin.UserId),
                CreateRate(StudioType.Video, 1800m, 900m, 10000m, admin.UserId));
            await context.SaveChangesAsync();
        }

        if (!await context.StudioRooms.AnyAsync())
        {
            context.StudioRooms.AddRange(
                Room("POD-01", "Podcast Wing", StudioType.Podcast, 1, "Four-mic podcast booth with acoustic treatment"),
                Room("POD-02", "Podcast Wing", StudioType.Podcast, 2, "Two-person interview booth"),
                Room("POD-03", "Podcast Wing", StudioType.Podcast, 3, "Quiet booth; scheduled acoustic panel service", RoomStatus.Maintenance),
                Room("AUD-01", "Audio Wing", StudioType.Audio, 4, "Vocal recording suite with isolation booth"),
                Room("AUD-02", "Audio Wing", StudioType.Audio, 5, "Mixing room with near-field monitors"),
                Room("AUD-03", "Audio Wing", StudioType.Audio, 6, "Live instrument recording room"),
                Room("VID-01", "Visual Wing", StudioType.Video, 7, "Two-camera video podcast set"),
                Room("VID-02", "Visual Wing", StudioType.Video, 8, "Creator video set with lighting grid"),
                Room("VID-03", "Visual Wing", StudioType.Video, 9, "Product photography and video cyclorama"),
                Room("EDIT-01", "Post-production", StudioType.Audio, 10, "Sound editing workstation"),
                Room("EDIT-02", "Post-production", StudioType.Video, 11, "Color grading workstation"),
                Room("LIVE-01", "Live Rooms", StudioType.Video, 12, "Livestream room with control desk"));
            await context.SaveChangesAsync();
        }

        // Seed a small, clearly labelled demonstration history for a populated first launch.
        if (!await context.StudioSessions.AnyAsync())
        {
            var now = DateTime.UtcNow;
            var podcastTeam = new StudioClient { ClientName = "The Northstar Show", StudioType = StudioType.Podcast, Notes = "Demo sample team" };
            var audioTeam = new StudioClient { ClientName = "Silver Kite Audio", StudioType = StudioType.Audio, Notes = "Demo sample team" };
            var videoTeam = new StudioClient { ClientName = "Frame by Frame", StudioType = StudioType.Video, Notes = "Demo sample team" };
            var activeTeam = new StudioClient { ClientName = "Orbit Creators", StudioType = StudioType.Video, Notes = "Demo active session" };
            context.StudioClients.AddRange(podcastTeam, audioTeam, videoTeam, activeTeam);
            await context.SaveChangesAsync();

            var podcastRoom = await context.StudioRooms.FirstAsync(r => r.RoomCode == "POD-01");
            var audioRoom = await context.StudioRooms.FirstAsync(r => r.RoomCode == "AUD-01");
            var videoRoom = await context.StudioRooms.FirstAsync(r => r.RoomCode == "VID-01");
            var activeRoom = await context.StudioRooms.FirstAsync(r => r.RoomCode == "VID-02");

            var podcastSession = new StudioSession
            {
                StudioClient = podcastTeam, Room = podcastRoom, StartedAt = now.AddHours(-5), EndedAt = now.AddHours(-3),
                SessionStatus = SessionStatus.Completed, CalculatedCharge = 1350m, CreatedByUserId = admin.UserId,
                ClosedByUserId = admin.UserId, RateSnapshot = "Demo rate: Podcast, 2 billable hours"
            };
            var audioSession = new StudioSession
            {
                StudioClient = audioTeam, Room = audioRoom, StartedAt = now.AddHours(-3), EndedAt = now.AddHours(-1.5),
                SessionStatus = SessionStatus.Completed, CalculatedCharge = 1800m, CreatedByUserId = admin.UserId,
                ClosedByUserId = admin.UserId, RateSnapshot = "Demo rate: Audio, 2 billable hours"
            };
            var videoSession = new StudioSession
            {
                StudioClient = videoTeam, Room = videoRoom, StartedAt = now.AddHours(-1.5), EndedAt = now.AddMinutes(-15),
                SessionStatus = SessionStatus.Completed, CalculatedCharge = 2700m, CreatedByUserId = admin.UserId,
                ClosedByUserId = admin.UserId, RateSnapshot = "Demo rate: Video, 2 billable hours"
            };
            var activeSession = new StudioSession
            {
                StudioClient = activeTeam, Room = activeRoom, StartedAt = now.AddMinutes(-38),
                SessionStatus = SessionStatus.Active, CreatedByUserId = admin.UserId
            };
            context.StudioSessions.AddRange(podcastSession, audioSession, videoSession, activeSession);
            await context.SaveChangesAsync();

            context.Payments.AddRange(
                DemoPayment("DEMO-POD-001", podcastSession, 1350m, PaymentMethod.UPI, admin.UserId),
                DemoPayment("DEMO-AUD-001", audioSession, 1800m, PaymentMethod.Card, admin.UserId),
                DemoPayment("DEMO-VID-001", videoSession, 2700m, PaymentMethod.Cash, admin.UserId));
            await context.SaveChangesAsync();
        }

        if (!await context.AuditLogs.AnyAsync())
        {
            context.AuditLogs.Add(new AuditLog
            {
                UserId = admin.UserId, Action = "SYSTEM_INITIALIZE", EntityType = "System",
                OccurredAt = DateTime.UtcNow,
                Summary = "StudioFlow initialized with creator rooms, studio rates, and demo accounts."
            });
            await context.SaveChangesAsync();
        }
    }

    private static StudioRate CreateRate(StudioType type, decimal firstHour, decimal additionalHour, decimal dailyCap, int adminId) => new()
    {
        StudioType = type, FirstHourRate = firstHour, AdditionalHourRate = additionalHour,
        GraceMinutes = 10, DailyMaximum = dailyCap, PartialHourPolicy = PartialHourPolicy.StartedHour,
        EffectiveFrom = DateTime.UtcNow, IsActive = true, CreatedByUserId = adminId
    };

    private static StudioRoom Room(string code, string zone, StudioType type, int order, string notes, RoomStatus status = RoomStatus.Available) => new()
    {
        RoomCode = code, ZoneName = zone, StudioType = type, OperationalStatus = status,
        DisplayOrder = order, Notes = notes, CreatedAt = DateTime.UtcNow
    };

    private static Payment DemoPayment(string code, StudioSession session, decimal amount, PaymentMethod method, int userId) => new()
    {
        TransactionCode = code, Session = session, SessionId = session.SessionId, Amount = amount,
        PaymentMethod = method, PaymentStatus = PaymentStatus.Paid, PaidAt = session.EndedAt,
        RecordedByUserId = userId, Notes = "StudioFlow demonstration sample"
    };
}
