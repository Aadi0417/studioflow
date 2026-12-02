using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ParkEase.Core.Entities;
using ParkEase.Core.Enums;
using ParkEase.Data;
using ParkEase.Services;
using Xunit;

namespace ParkEase.Tests;

public class BusinessRuleTests
{
    private ParkEaseDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ParkEaseDbContext>()
            .UseInMemoryDatabase(databaseName: "BR_Test_Db_" + Guid.NewGuid())
            .Options;
        var context = new ParkEaseDbContext(options);
        DbInitializer.SeedAsync(context).GetAwaiter().GetResult();
        return context;
    }

    [Fact]
    public void CreatorNameNormalization_CollapsesWhitespaceAndKeepsWordsReadable()
    {
        string raw = "  North   Star Audio  ";
        string normalized = StudioSessionService.NormalizeClientName(raw);
        Assert.Equal("North Star Audio", normalized);
    }

    [Fact]
    public async Task StartSession_DuplicateActiveCreatorTeam_ThrowsException()
    {
        // BR-01: A vehicle has at most one active session
        using var context = CreateInMemoryContext();
        var audit = new AuditLogService(context);
        var allocation = new StudioRoomAllocationService(context);
        var billing = new BillingService();
        var sessionService = new StudioSessionService(context, allocation, billing, audit);

        var admin = await context.Users.FirstAsync(u => u.Role == UserRole.Administrator);

        await sessionService.StartSessionAsync("North Star Audio", StudioType.Audio, null, admin.UserId);

        // Repeated whitespace and casing should still identify the same active team.
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sessionService.StartSessionAsync("north   star audio", StudioType.Audio, null, admin.UserId));
    }

    [Fact]
    public async Task StartSession_IncompatibleStudioTypeForRoom_ThrowsException()
    {
        // BR-04: StudioClient type must be compatible with slot
        using var context = CreateInMemoryContext();
        var audit = new AuditLogService(context);
        var allocation = new StudioRoomAllocationService(context);
        var billing = new BillingService();
        var sessionService = new StudioSessionService(context, allocation, billing, audit);

        var admin = await context.Users.FirstAsync(u => u.Role == UserRole.Administrator);
        var podcastRoom = await context.StudioRooms.FirstAsync(s => s.StudioType == StudioType.Podcast);

        // An audio team cannot be assigned to a podcast booth.
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sessionService.StartSessionAsync("Silver Kite Media", StudioType.Audio, podcastRoom.RoomId, admin.UserId));
    }

    [Fact]
    public async Task StartSession_MaintenanceRoom_ThrowsException()
    {
        // BR-05: Maintenance/unavailable slots cannot be allocated
        using var context = CreateInMemoryContext();
        var audit = new AuditLogService(context);
        var allocation = new StudioRoomAllocationService(context);
        var billing = new BillingService();
        var sessionService = new StudioSessionService(context, allocation, billing, audit);

        var admin = await context.Users.FirstAsync(u => u.Role == UserRole.Administrator);
        var maintenanceRoom = await context.StudioRooms.FirstAsync(s => s.OperationalStatus == RoomStatus.Maintenance);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sessionService.StartSessionAsync("Silver Kite Media", maintenanceRoom.StudioType, maintenanceRoom.RoomId, admin.UserId));
    }

    [Fact]
    public async Task EndSession_CannotSettleTwice_ThrowsException()
    {
        // BR-07: Completed session cannot be billed/exited again
        using var context = CreateInMemoryContext();
        var audit = new AuditLogService(context);
        var allocation = new StudioRoomAllocationService(context);
        var billing = new BillingService();
        var sessionService = new StudioSessionService(context, allocation, billing, audit);

        var admin = await context.Users.FirstAsync(u => u.Role == UserRole.Administrator);

        var session = await sessionService.StartSessionAsync("Silver Kite Media", StudioType.Audio, null, admin.UserId);

        // Complete exit first time
        var receipt = await sessionService.CompleteSessionAndPayAsync(session.SessionId, 40m, PaymentMethod.Cash, admin.UserId);
        Assert.NotNull(receipt);
        Assert.StartsWith("TXN-", receipt.TransactionCode);

        // Attempt exit second time
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sessionService.CompleteSessionAndPayAsync(session.SessionId, 40m, PaymentMethod.Cash, admin.UserId));
    }

    [Fact]
    public async Task Authentication_DeactivatedUser_CannotLogin()
    {
        using var context = CreateInMemoryContext();
        var hasher = new PasswordHasher();
        var audit = new AuditLogService(context);
        var authService = new AuthenticationService(context, hasher, audit);

        // Deactivate operator
        var op = await context.Users.FirstAsync(u => u.Username == "operator");
        op.IsActive = false;
        await context.SaveChangesAsync();

        var result = await authService.LoginAsync("operator", "Operator@123");
        Assert.False(result.Success);
        Assert.Contains("deactivated", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }
}
