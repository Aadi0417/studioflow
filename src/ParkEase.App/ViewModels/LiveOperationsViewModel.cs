using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using ParkEase.Core.DTOs;
using ParkEase.Core.Entities;
using ParkEase.Core.Enums;
using ParkEase.Core.Interfaces;
using ParkEase.Data;

namespace ParkEase.App.ViewModels;

public partial class RoomDisplayItem : ObservableObject
{
    public int RoomId { get; set; }
    public string RoomCode { get; set; } = string.Empty;
    public string ZoneName { get; set; } = string.Empty;
    public StudioType StudioType { get; set; }

    [ObservableProperty]
    private RoomStatus _status;

    [ObservableProperty]
    private string? _currentClient;

    [ObservableProperty]
    private DateTime? _entryTime;

    [ObservableProperty]
    private int? _activeSessionId;

    public string StatusBadgeColor => Status switch
    {
        RoomStatus.Available => "#10B981",    // Emerald Green
        RoomStatus.Occupied => "#EF4444",     // Crimson Red
        RoomStatus.Maintenance => "#F59E0B",  // Amber Orange
        _ => "#6B7280"
    };

    public string StudioTypeLabel => StudioType switch
    {
        StudioType.Podcast => "🎙️ Podcast Booth",
        StudioType.Audio => "🎧 Audio Suite",
        _ => "🎥 Video Studio"
    };
}

public partial class LiveOperationsViewModel : ViewModelBase
{
    private readonly ParkEaseDbContext _context;
    private readonly IStudioSessionService _sessionService;
    private readonly IStudioRoomAllocationService _allocationService;
    private readonly IAuthenticationService _authService;

    [ObservableProperty]
    private ObservableCollection<RoomDisplayItem> _rooms = new();

    [ObservableProperty]
    private ObservableCollection<RoomDisplayItem> _visibleRooms = new();

    public ObservableCollection<string> RoomFilters { get; } = new()
    {
        "All rooms", "Available", "In session", "Maintenance", "Podcast", "Audio", "Video"
    };

    [ObservableProperty]
    private string _selectedRoomFilter = "All rooms";

    [ObservableProperty]
    private string _roomSearchText = string.Empty;

    [ObservableProperty]
    private ObservableCollection<StudioSession> _activeSessions = new();

    [ObservableProperty]
    private RoomDisplayItem? _selectedRoom;

    [ObservableProperty]
    private DashboardMetricsDto _metrics = new();

    // Available categories & methods for binding
    public ObservableCollection<StudioType> AvailableStudioTypes { get; } = new()
    {
        StudioType.Audio,
        StudioType.Podcast,
        StudioType.Video
    };

    public ObservableCollection<PaymentMethod> AvailablePaymentMethods { get; } = new()
    {
        PaymentMethod.Cash,
        PaymentMethod.UPI,
        PaymentMethod.Card
    };

    // Quick Entry Dialog State
    [ObservableProperty]
    private bool _isEntryModalOpen;

    [ObservableProperty]
    private string _entryPlate = string.Empty;

    [ObservableProperty]
    private StudioType _entryStudioType = StudioType.Audio;

    partial void OnEntryStudioTypeChanged(StudioType value)
    {
        if (IsEntryModalOpen)
            _ = UpdateEntryRecommendationAsync();
    }

    partial void OnSelectedRoomFilterChanged(string value) => ApplyRoomFilter();

    partial void OnRoomSearchTextChanged(string value) => ApplyRoomFilter();

    [ObservableProperty]
    private string? _entryRecommendationMessage;

    [ObservableProperty]
    private string? _entryErrorMessage;

    [ObservableProperty]
    private string? _entrySuccessMessage;

    // Quick Exit & Billing Dialog State
    [ObservableProperty]
    private bool _isExitModalOpen;

    [ObservableProperty]
    private string _exitSearchQuery = string.Empty;

    [ObservableProperty]
    private BillingBreakdown? _currentBilling;

    [ObservableProperty]
    private PaymentMethod _selectedPaymentMethod = PaymentMethod.Cash;

    [ObservableProperty]
    private PaymentReceiptDto? _lastReceipt;

    [ObservableProperty]
    private bool _isReceiptModalOpen;

    [ObservableProperty]
    private string? _exitErrorMessage;

    public bool IsAdmin => _authService.CurrentUser?.Role == UserRole.Administrator;
    public string OperatorName => _authService.CurrentUser?.DisplayName ?? "Operator";

    public LiveOperationsViewModel(
        ParkEaseDbContext context,
        IStudioSessionService sessionService,
        IStudioRoomAllocationService allocationService,
        IAuthenticationService authService)
    {
        _context = context;
        _sessionService = sessionService;
        _allocationService = allocationService;
        _authService = authService;
    }

    [RelayCommand]
    public async Task RefreshDataAsync()
    {
        try
        {
            var dbRooms = await _context.StudioRooms
                .OrderBy(s => s.DisplayOrder)
                .ThenBy(s => s.RoomCode)
                .ToListAsync();

            var active = await _context.StudioSessions
                .Include(s => s.StudioClient)
                .Include(s => s.Room)
                .Include(s => s.CreatedByUser)
                .Where(s => s.SessionStatus == SessionStatus.Active)
                .OrderByDescending(s => s.StartedAt)
                .ToListAsync();

            ActiveSessions = new ObservableCollection<StudioSession>(active);

            var items = new ObservableCollection<RoomDisplayItem>();
            foreach (var room in dbRooms)
            {
                var matchingActive = active.FirstOrDefault(s => s.RoomId == room.RoomId);
                var item = new RoomDisplayItem
                {
                    RoomId = room.RoomId,
                    RoomCode = room.RoomCode,
                    ZoneName = room.ZoneName,
                    StudioType = room.StudioType,
                    Status = room.OperationalStatus == RoomStatus.Maintenance
                        ? RoomStatus.Maintenance
                        : (matchingActive != null ? RoomStatus.Occupied : RoomStatus.Available),
                    CurrentClient = matchingActive?.StudioClient?.ClientName,
                    EntryTime = matchingActive?.StartedAt,
                    ActiveSessionId = matchingActive?.SessionId
                };
                items.Add(item);
            }

            Rooms = items;
            if (SelectedRoom == null || !items.Any(r => r.RoomId == SelectedRoom.RoomId))
                SelectedRoom = items.FirstOrDefault();
            ApplyRoomFilter();

            int total = Rooms.Count;
            int maint = Rooms.Count(s => s.Status == RoomStatus.Maintenance);
            int usable = total - maint;
            int occ = Rooms.Count(s => s.Status == RoomStatus.Occupied);
            int avail = usable - occ;

            Metrics = new DashboardMetricsDto
            {
                TotalCapacity = total,
                UsableCapacity = usable,
                OccupiedRooms = occ,
                AvailableRooms = avail > 0 ? avail : 0,
                MaintenanceRooms = maint,
                RoomUtilizationPercentage = usable > 0 ? Math.Round(((double)occ / usable) * 100.0, 1) : 0,
                ActiveSessions = occ
            };
        }
        catch
        {
            // Safeguard UI on refresh
        }
    }

    private void ApplyRoomFilter()
    {
        IEnumerable<RoomDisplayItem> query = Rooms;
        var filter = SelectedRoomFilter;
        query = filter switch
        {
            "Available" => query.Where(r => r.Status == RoomStatus.Available),
            "In session" => query.Where(r => r.Status == RoomStatus.Occupied),
            "Maintenance" => query.Where(r => r.Status == RoomStatus.Maintenance),
            "Podcast" => query.Where(r => r.StudioType == StudioType.Podcast),
            "Audio" => query.Where(r => r.StudioType == StudioType.Audio),
            "Video" => query.Where(r => r.StudioType == StudioType.Video),
            _ => query
        };
        if (!string.IsNullOrWhiteSpace(RoomSearchText))
        {
            var term = RoomSearchText.Trim();
            query = query.Where(r => r.RoomCode.Contains(term, StringComparison.OrdinalIgnoreCase)
                || r.ZoneName.Contains(term, StringComparison.OrdinalIgnoreCase)
                || (r.CurrentClient?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }
        VisibleRooms = new ObservableCollection<RoomDisplayItem>(query);
    }

    [RelayCommand]
    public void SelectRoom(RoomDisplayItem? room)
    {
        SelectedRoom = room;
    }

    [RelayCommand]
    public async Task OpenEntryModalAsync()
    {
        EntryPlate = string.Empty;
        EntryErrorMessage = null;
        EntrySuccessMessage = null;
        EntryRecommendationMessage = null;
        IsEntryModalOpen = true;
        await UpdateEntryRecommendationAsync();
    }

    [RelayCommand]
    public void CloseEntryModal()
    {
        IsEntryModalOpen = false;
        EntryErrorMessage = null;
        EntrySuccessMessage = null;
    }

    [RelayCommand]
    public void CloseExitModal()
    {
        IsExitModalOpen = false;
        ExitErrorMessage = null;
        CurrentBilling = null;
    }

    [RelayCommand]
    public async Task UpdateEntryRecommendationAsync()
    {
        try
        {
            var rec = await _allocationService.RecommendRoomAsync(EntryStudioType);
            EntryRecommendationMessage = rec.Message;
        }
        catch (Exception ex)
        {
            EntryRecommendationMessage = ex.Message;
        }
    }

    [RelayCommand]
    public async Task ConfirmEntryAsync()
    {
        EntryErrorMessage = null;
        EntrySuccessMessage = null;

        if (string.IsNullOrWhiteSpace(EntryPlate))
        {
            EntryErrorMessage = "Enter a creator or team name to start the session.";
            return;
        }

        try
        {
            int currentUserId = _authService.CurrentUser?.UserId ?? 1;
            var preferredRoomId = SelectedRoom is { Status: RoomStatus.Available } room && room.StudioType == EntryStudioType
                ? room.RoomId
                : (int?)null;
            var session = await _sessionService.StartSessionAsync(
                EntryPlate,
                EntryStudioType,
                preferredRoomId,
                currentUserId);

            EntrySuccessMessage = $"Session started for {session.StudioClient?.ClientName} in room {session.Room?.RoomCode}.";
            await RefreshDataAsync();
            await Task.Delay(1000);
            IsEntryModalOpen = false;
        }
        catch (Exception ex)
        {
            EntryErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    public void OpenExitModal(string? initialQuery = null)
    {
        ExitSearchQuery = initialQuery ?? SelectedRoom?.CurrentClient ?? string.Empty;
        CurrentBilling = null;
        ExitErrorMessage = null;
        IsExitModalOpen = true;

        if (!string.IsNullOrWhiteSpace(ExitSearchQuery))
        {
            CalculateExitBillingAsync().ConfigureAwait(false);
        }
    }

    [RelayCommand]
    public async Task CalculateExitBillingAsync()
    {
        ExitErrorMessage = null;
        CurrentBilling = null;

        if (string.IsNullOrWhiteSpace(ExitSearchQuery))
        {
            ExitErrorMessage = "Enter a client team or active session ID.";
            return;
        }

        try
        {
            CurrentBilling = await _sessionService.PrepareSessionBillingAsync(ExitSearchQuery);
        }
        catch (Exception ex)
        {
            ExitErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    public async Task ConfirmPaymentAndExitAsync()
    {
        if (CurrentBilling == null)
        {
            ExitErrorMessage = "Please calculate billing first.";
            return;
        }

        try
        {
            int currentUserId = _authService.CurrentUser?.UserId ?? 1;
            var receipt = await _sessionService.CompleteSessionAndPayAsync(
                CurrentBilling.SessionId,
                CurrentBilling.FinalTotal,
                SelectedPaymentMethod,
                currentUserId);

            LastReceipt = receipt;
            IsExitModalOpen = false;
            IsReceiptModalOpen = true;

            await RefreshDataAsync();
        }
        catch (Exception ex)
        {
            ExitErrorMessage = $"Payment failed: {ex.Message}";
        }
    }

    [RelayCommand]
    public void CloseReceiptModal()
    {
        IsReceiptModalOpen = false;
        LastReceipt = null;
    }

    [RelayCommand]
    public async Task ToggleSelectedRoomMaintenanceAsync()
    {
        if (!IsAdmin || SelectedRoom == null) return;

        var dbRoom = await _context.StudioRooms.FindAsync(SelectedRoom.RoomId);
        if (dbRoom == null) return;

        bool isOccupied = await _context.StudioSessions.AnyAsync(s => s.RoomId == dbRoom.RoomId && s.SessionStatus == SessionStatus.Active);
        if (isOccupied)
        {
            ExitErrorMessage = $"Room {dbRoom.RoomCode} is currently occupied and cannot be put into maintenance.";
            return;
        }

        dbRoom.OperationalStatus = dbRoom.OperationalStatus == RoomStatus.Maintenance
            ? RoomStatus.Available
            : RoomStatus.Maintenance;

        await _context.SaveChangesAsync();
        await RefreshDataAsync();
    }
}
