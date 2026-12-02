using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using ParkEase.Core.DTOs;
using ParkEase.Core.Entities;
using ParkEase.Core.Interfaces;
using ParkEase.Data;

namespace ParkEase.App.ViewModels;

public partial class DashboardViewModel : ViewModelBase
{
    private readonly IReportingService _reportingService;
    private readonly ParkEaseDbContext _context;

    [ObservableProperty]
    private DashboardMetricsDto _metrics = new();

    [ObservableProperty]
    private ObservableCollection<Payment> _recentPayments = new();

    [ObservableProperty]
    private ObservableCollection<AuditLog> _recentActivities = new();

    [ObservableProperty]
    private ObservableCollection<RevenueChartItem> _weeklyRevenue = new();

    [ObservableProperty]
    private string _selectedFilter = "Today";

    private readonly IAuthenticationService _authService;

    public string TodayLabel => DateTime.Now.ToString("dddd, d MMMM yyyy");
    public string Greeting => DateTime.Now.Hour switch
    {
        < 12 => "Good morning",
        < 17 => "Good afternoon",
        _ => "Good evening"
    };
    public string DisplayName => _authService.CurrentUser?.DisplayName ?? "Studio team";

    public DashboardViewModel(IReportingService reportingService, ParkEaseDbContext context, IAuthenticationService authService)
    {
        _reportingService = reportingService;
        _context = context;
        _authService = authService;
    }

    [RelayCommand]
    public async Task LoadMetricsAsync()
    {
        try
        {
            Metrics = await _reportingService.GetDashboardMetricsAsync();

            var payments = await _context.Payments
                .Include(p => p.Session)
                    .ThenInclude(s => s!.StudioClient)
                .OrderByDescending(p => p.PaidAt)
                .Take(5)
                .ToListAsync();

            RecentPayments = new ObservableCollection<Payment>(payments);

            var logs = await _context.AuditLogs
                .OrderByDescending(a => a.OccurredAt)
                .Take(5)
                .ToListAsync();

            RecentActivities = new ObservableCollection<AuditLog>(logs);

            var weekStart = DateTime.UtcNow.Date.AddDays(-6);
            var weekPayments = await _context.Payments
                .Where(p => p.PaymentStatus == ParkEase.Core.Enums.PaymentStatus.Paid && p.PaidAt >= weekStart)
                .ToListAsync();
            var dayTotals = Enumerable.Range(0, 7)
                .Select(offset =>
                {
                    var day = weekStart.AddDays(offset);
                    var total = weekPayments.Where(p => p.PaidAt?.Date == day.Date).Sum(p => p.Amount);
                    return (Day: day, Total: total);
                })
                .ToArray();
            var max = dayTotals.Max(x => x.Total);
            WeeklyRevenue = new ObservableCollection<RevenueChartItem>(dayTotals.Select(x => new RevenueChartItem
            {
                DayLabel = x.Day.ToString("ddd"),
                Amount = x.Total,
                AmountLabel = x.Total >= 1000 ? $"₹{x.Total / 1000m:0.#}k" : $"₹{x.Total:0}",
                BarHeight = max > 0 ? Math.Max(8, (double)(x.Total / max) * 126) : 8,
                IsToday = x.Day.Date == DateTime.UtcNow.Date
            }));
        }
        catch
        {
            // Safeguard
        }
    }
}

public sealed class RevenueChartItem
{
    public string DayLabel { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public string AmountLabel { get; init; } = string.Empty;
    public double BarHeight { get; init; }
    public bool IsToday { get; init; }
}
