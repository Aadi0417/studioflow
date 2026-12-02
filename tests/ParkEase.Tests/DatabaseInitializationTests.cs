using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ParkEase.Core.Enums;
using ParkEase.Data;
using Xunit;

namespace ParkEase.Tests;

public class DatabaseInitializationTests
{
    private ParkEaseDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ParkEaseDbContext>()
            .UseInMemoryDatabase(databaseName: "StudioFlow_Test_Db_" + System.Guid.NewGuid())
            .Options;
        return new ParkEaseDbContext(options);
    }

    [Fact]
    public async Task SeedAsync_CreatesStudioAccountsRatesAndRoomsWithoutDuplicates()
    {
        using var context = CreateInMemoryContext();

        // First seeding
        await DbInitializer.SeedAsync(context);

        // Verify users
        var admin = await context.Users.FirstOrDefaultAsync(u => u.Username == "admin");
        var op = await context.Users.FirstOrDefaultAsync(u => u.Username == "operator");
        Assert.NotNull(admin);
        Assert.NotNull(op);
        Assert.Equal(UserRole.Administrator, admin.Role);
        Assert.Equal(UserRole.Operator, op.Role);

        // Verify rates
        var rates = await context.StudioRates.ToListAsync();
        Assert.Equal(3, rates.Count);
        Assert.Contains(rates, r => r.StudioType == StudioType.Podcast && r.FirstHourRate == 900.00m);
        Assert.Contains(rates, r => r.StudioType == StudioType.Audio && r.FirstHourRate == 1200.00m);
        Assert.Contains(rates, r => r.StudioType == StudioType.Video && r.FirstHourRate == 1800.00m);

        // Verify slots
        var slots = await context.StudioRooms.ToListAsync();
        Assert.Equal(12, slots.Count);
        Assert.Contains(slots, s => s.RoomCode == "AUD-01" && s.StudioType == StudioType.Audio);
        Assert.Contains(slots, s => s.RoomCode == "POD-01" && s.StudioType == StudioType.Podcast);
        Assert.Contains(slots, s => s.RoomCode == "VID-01" && s.StudioType == StudioType.Video);

        // Verify repeatability / idempotency (seed again)
        await DbInitializer.SeedAsync(context);
        var usersCount = await context.Users.CountAsync();
        Assert.Equal(2, usersCount);
    }
}
