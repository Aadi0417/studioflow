using System;
using System.IO;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ParkEase.Core.DTOs;
using ParkEase.Core.Interfaces;

namespace ParkEase.App.ViewModels;

public partial class AnalyticsViewModel : ViewModelBase
{
    private readonly IReportingService _reportingService;

    [ObservableProperty]
    private DashboardMetricsDto _metrics = new();

    [ObservableProperty]
    private string _exportMessage = string.Empty;

    public AnalyticsViewModel(IReportingService reportingService)
    {
        _reportingService = reportingService;
    }

    [RelayCommand]
    public async Task LoadAnalyticsAsync()
    {
        Metrics = await _reportingService.GetDashboardMetricsAsync();
    }

    [RelayCommand]
    public async Task ExportTransactionsCsvAsync()
    {
        try
        {
            DateTime from = DateTime.UtcNow.AddDays(-30);
            DateTime to = DateTime.UtcNow.AddDays(1);
            string csv = await _reportingService.ExportTransactionsToCsvAsync(from, to);

            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), $"StudioFlow_Transactions_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv");
            await File.WriteAllTextAsync(path, csv);

            ExportMessage = $"Successfully exported transactions to:\n{path}";
        }
        catch (Exception ex)
        {
            ExportMessage = $"Export failed: {ex.Message}";
        }
    }

    [RelayCommand]
    public async Task ExportSessionsCsvAsync()
    {
        try
        {
            DateTime from = DateTime.UtcNow.AddDays(-30);
            DateTime to = DateTime.UtcNow.AddDays(1);
            string csv = await _reportingService.ExportSessionsToCsvAsync(from, to);

            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), $"StudioFlow_Sessions_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv");
            await File.WriteAllTextAsync(path, csv);

            ExportMessage = $"Successfully exported sessions to:\n{path}";
        }
        catch (Exception ex)
        {
            ExportMessage = $"Export failed: {ex.Message}";
        }
    }
}
