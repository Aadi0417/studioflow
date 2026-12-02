using System;
using ParkEase.Core.Entities;
using ParkEase.Core.Enums;
using ParkEase.Services;
using Xunit;

namespace ParkEase.Tests;

public class BillingServiceTests
{
    private readonly BillingService _billingService = new();

    private StudioRate CreateSampleFourWheelerRate()
    {
        return new StudioRate
        {
            RateId = 1,
            StudioType = StudioType.Audio,
            FirstHourRate = 40.00m,
            AdditionalHourRate = 20.00m,
            GraceMinutes = 15,
            DailyMaximum = 250.00m,
            PartialHourPolicy = PartialHourPolicy.StartedHour,
            IsActive = true
        };
    }

    [Fact]
    public void CalculateCharge_WithinGracePeriod_ShouldBeZero()
    {
        var rate = CreateSampleFourWheelerRate();
        var entryAt = new DateTime(2026, 10, 28, 10, 0, 0);
        var exitAt = entryAt.AddMinutes(12); // Under 15m grace

        var session = new StudioSession
        {
            SessionId = 1,
            StartedAt = entryAt,
            StudioClient = new StudioClient { ClientName = "KA01AB1234", StudioType = StudioType.Audio }
        };

        var result = _billingService.CalculateCharge(session, rate, exitAt);

        Assert.True(result.WithinGracePeriod);
        Assert.Equal(0m, result.FinalTotal);
        Assert.Equal(0, result.BillableHours);
    }

    [Fact]
    public void CalculateCharge_FirstBillableHour_ShouldChargeFirstHourRate()
    {
        var rate = CreateSampleFourWheelerRate();
        var entryAt = new DateTime(2026, 10, 28, 10, 0, 0);
        var exitAt = entryAt.AddMinutes(45); // >15m grace, <= 60m

        var session = new StudioSession
        {
            SessionId = 2,
            StartedAt = entryAt,
            StudioClient = new StudioClient { ClientName = "KA01AB1234", StudioType = StudioType.Audio }
        };

        var result = _billingService.CalculateCharge(session, rate, exitAt);

        Assert.False(result.WithinGracePeriod);
        Assert.Equal(1, result.BillableHours);
        Assert.Equal(40.00m, result.FinalTotal);
    }

    [Fact]
    public void CalculateCharge_ThreeHoursFifteenMinutes_ShouldMatchSpecRule()
    {
        // Spec Section 10.1 & Section 12 test:
        // Four-wheeler parks 3h15m: 40 + (3 * 20) = 100
        var rate = CreateSampleFourWheelerRate();
        var entryAt = new DateTime(2026, 10, 28, 10, 0, 0);
        var exitAt = entryAt.AddHours(3).AddMinutes(15);

        var session = new StudioSession
        {
            SessionId = 3,
            StartedAt = entryAt,
            StudioClient = new StudioClient { ClientName = "KA01AB1234", StudioType = StudioType.Audio }
        };

        var result = _billingService.CalculateCharge(session, rate, exitAt);

        Assert.Equal(4, result.BillableHours); // 3h15 rounds up to 4 billable hours
        Assert.Equal(100.00m, result.FinalTotal); // 40 + (3 * 20) = 100
    }

    [Fact]
    public void CalculateCharge_ExceedingDailyMaximum_ShouldCapAtMaximum()
    {
        var rate = CreateSampleFourWheelerRate(); // Cap = 250
        var entryAt = new DateTime(2026, 10, 28, 0, 0, 0);
        var exitAt = entryAt.AddHours(20); // 40 + (19 * 20) = 420

        var session = new StudioSession
        {
            SessionId = 4,
            StartedAt = entryAt,
            StudioClient = new StudioClient { ClientName = "KA01AB1234", StudioType = StudioType.Audio }
        };

        var result = _billingService.CalculateCharge(session, rate, exitAt);

        Assert.Equal(420.00m, result.Subtotal);
        Assert.Equal(250.00m, result.FinalTotal);
        Assert.Equal(170.00m, result.CapDiscountApplied);
    }

    [Fact]
    public void CalculateCharge_ExitBeforeEntry_ThrowsInvalidOperationException()
    {
        // BR-06: Exit time must be later than entry time
        var rate = CreateSampleFourWheelerRate();
        var entryAt = new DateTime(2026, 10, 28, 10, 0, 0);
        var exitAt = entryAt.AddMinutes(-10);

        var session = new StudioSession
        {
            SessionId = 5,
            StartedAt = entryAt,
            StudioClient = new StudioClient { ClientName = "KA01AB1234", StudioType = StudioType.Audio }
        };

        Assert.Throws<InvalidOperationException>(() => _billingService.CalculateCharge(session, rate, exitAt));
    }
}
