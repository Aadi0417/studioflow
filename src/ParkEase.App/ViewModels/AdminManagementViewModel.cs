using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using ParkEase.Core.Entities;
using ParkEase.Core.Enums;
using ParkEase.Core.Interfaces;
using ParkEase.Data;

namespace ParkEase.App.ViewModels;

public partial class AdminManagementViewModel : ViewModelBase
{
    private readonly ParkEaseDbContext _context;
    private readonly IPasswordHasher _hasher;
    private readonly IAuditLogService _auditLog;
    private readonly IAuthenticationService _authService;

    public ObservableCollection<UserRole> AvailableUserRoles { get; } = new()
    {
        UserRole.Operator,
        UserRole.Administrator
    };

    public ObservableCollection<StudioType> AvailableStudioTypes { get; } = new()
    {
        StudioType.Audio,
        StudioType.Podcast,
        StudioType.Video
    };

    // Users
    [ObservableProperty]
    private ObservableCollection<User> _users = new();

    [ObservableProperty]
    private string _newUsername = string.Empty;

    [ObservableProperty]
    private string _newDisplayName = string.Empty;

    [ObservableProperty]
    private string _newPassword = string.Empty;

    [ObservableProperty]
    private UserRole _newRole = UserRole.Operator;

    // Rooms
    [ObservableProperty]
    private ObservableCollection<StudioRoom> _rooms = new();

    [ObservableProperty]
    private string _newRoomCode = string.Empty;

    [ObservableProperty]
    private string _newZoneName = "Main Floor";

    [ObservableProperty]
    private StudioType _newStudioType = StudioType.Audio;

    // Rates
    [ObservableProperty]
    private ObservableCollection<StudioRate> _rates = new();

    [ObservableProperty]
    private StudioType _newRateStudioType = StudioType.Audio;

    [ObservableProperty]
    private decimal _newFirstHourRate = 1200m;

    [ObservableProperty]
    private decimal _newAdditionalHourRate = 600m;

    [ObservableProperty]
    private int _newGraceMinutes = 10;

    [ObservableProperty]
    private decimal _newDailyMaximum = 7000m;

    // Audit
    [ObservableProperty]
    private ObservableCollection<AuditLog> _auditLogs = new();

    [ObservableProperty]
    private string? _statusMessage;

    public bool IsAdmin => _authService.CurrentUser?.Role == UserRole.Administrator;

    public AdminManagementViewModel(
        ParkEaseDbContext context,
        IPasswordHasher hasher,
        IAuditLogService auditLog,
        IAuthenticationService authService)
    {
        _context = context;
        _hasher = hasher;
        _auditLog = auditLog;
        _authService = authService;
    }

    [RelayCommand]
    public async Task LoadAllDataAsync()
    {
        try
        {
            var uList = await _context.Users.OrderBy(u => u.UserId).ToListAsync();
            Users = new ObservableCollection<User>(uList);

            var sList = await _context.StudioRooms.OrderBy(s => s.DisplayOrder).ToListAsync();
            Rooms = new ObservableCollection<StudioRoom>(sList);

            var rList = await _context.StudioRates.OrderBy(r => r.RateId).ToListAsync();
            Rates = new ObservableCollection<StudioRate>(rList);

            var aList = await _context.AuditLogs.OrderByDescending(a => a.OccurredAt).Take(100).ToListAsync();
            AuditLogs = new ObservableCollection<AuditLog>(aList);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Load error: {ex.Message}";
        }
    }

    [RelayCommand]
    public async Task CreateUserAsync()
    {
        if (!IsAdmin)
        {
            StatusMessage = "Access denied: Only Administrators can create users.";
            return;
        }

        if (string.IsNullOrWhiteSpace(NewUsername) || string.IsNullOrWhiteSpace(NewPassword))
        {
            StatusMessage = "Username and Password are required.";
            return;
        }

        string normalized = NewUsername.Trim().ToLowerInvariant();
        if (await _context.Users.AnyAsync(u => u.Username.ToLower() == normalized))
        {
            StatusMessage = $"Username '{normalized}' is already taken.";
            return;
        }

        var user = new User
        {
            Username = normalized,
            DisplayName = string.IsNullOrWhiteSpace(NewDisplayName) ? normalized : NewDisplayName.Trim(),
            PasswordHash = _hasher.HashPassword(NewPassword),
            Role = NewRole,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        await _auditLog.LogAsync(_authService.CurrentUser?.UserId, "CREATE_USER", "User", user.UserId, $"Created user account {user.Username} with role {user.Role}.");

        StatusMessage = $"User '{user.Username}' created successfully.";
        NewUsername = string.Empty;
        NewDisplayName = string.Empty;
        NewPassword = string.Empty;

        await LoadAllDataAsync();
    }

    [RelayCommand]
    public async Task ToggleUserStatusAsync(User? user)
    {
        if (!IsAdmin || user == null) return;
        if (user.UserId == _authService.CurrentUser?.UserId)
        {
            StatusMessage = "You cannot deactivate your own current administrator account.";
            return;
        }

        user.IsActive = !user.IsActive;
        await _context.SaveChangesAsync();

        await _auditLog.LogAsync(_authService.CurrentUser?.UserId, "TOGGLE_USER_STATUS", "User", user.UserId, $"Toggled active status of {user.Username} to {user.IsActive}.");
        StatusMessage = $"User '{user.Username}' active status updated to {user.IsActive}.";
        await LoadAllDataAsync();
    }

    [RelayCommand]
    public async Task CreateRoomAsync()
    {
        if (!IsAdmin) return;

        if (string.IsNullOrWhiteSpace(NewRoomCode))
        {
            StatusMessage = "Room code is required.";
            return;
        }

        string code = NewRoomCode.Trim().ToUpperInvariant();
        if (await _context.StudioRooms.AnyAsync(s => s.RoomCode == code))
        {
            StatusMessage = $"Room '{code}' already exists.";
            return;
        }

        var room = new StudioRoom
        {
            RoomCode = code,
            ZoneName = string.IsNullOrWhiteSpace(NewZoneName) ? "Default Section" : NewZoneName.Trim(),
            StudioType = NewStudioType,
            OperationalStatus = RoomStatus.Available,
            DisplayOrder = Rooms.Count + 1,
            CreatedAt = DateTime.UtcNow
        };

        _context.StudioRooms.Add(room);
        await _context.SaveChangesAsync();

        await _auditLog.LogAsync(_authService.CurrentUser?.UserId, "CREATE_STUDIO_ROOM", "StudioRoom", room.RoomId, $"Created room {room.RoomCode} in {room.ZoneName}.");
        StatusMessage = $"Room '{room.RoomCode}' created successfully.";
        NewRoomCode = string.Empty;

        await LoadAllDataAsync();
    }

    [RelayCommand]
    public async Task ToggleRoomMaintenanceAsync(StudioRoom? room)
    {
        if (!IsAdmin || room == null) return;

        bool isOccupied = await _context.StudioSessions.AnyAsync(s => s.RoomId == room.RoomId && s.SessionStatus == SessionStatus.Active);
        if (isOccupied)
        {
            StatusMessage = $"Room {room.RoomCode} is currently occupied and cannot be modified.";
            return;
        }

        room.OperationalStatus = room.OperationalStatus == RoomStatus.Maintenance
            ? RoomStatus.Available
            : RoomStatus.Maintenance;

        await _context.SaveChangesAsync();
        await _auditLog.LogAsync(_authService.CurrentUser?.UserId, "ROOM_MAINTENANCE_TOGGLE", "StudioRoom", room.RoomId, $"Changed {room.RoomCode} status to {room.OperationalStatus}.");
        StatusMessage = $"Room '{room.RoomCode}' set to {room.OperationalStatus}.";
        await LoadAllDataAsync();
    }

    [RelayCommand]
    public async Task CreateRateScheduleAsync()
    {
        if (!IsAdmin || _authService.CurrentUser is not { } currentUser) return;
        if (NewFirstHourRate <= 0 || NewAdditionalHourRate < 0 || NewGraceMinutes < 0 || NewGraceMinutes > 60 || NewDailyMaximum <= 0)
        {
            StatusMessage = "Enter a positive hourly rate and daily cap, with a grace period between 0 and 60 minutes.";
            return;
        }

        var activeRates = await _context.StudioRates
            .Where(r => r.StudioType == NewRateStudioType && r.IsActive)
            .ToListAsync();
        foreach (var previous in activeRates)
            previous.IsActive = false;

        var rate = new StudioRate
        {
            StudioType = NewRateStudioType,
            FirstHourRate = NewFirstHourRate,
            AdditionalHourRate = NewAdditionalHourRate,
            GraceMinutes = NewGraceMinutes,
            DailyMaximum = NewDailyMaximum,
            PartialHourPolicy = PartialHourPolicy.StartedHour,
            EffectiveFrom = DateTime.UtcNow,
            IsActive = true,
            CreatedByUserId = currentUser.UserId
        };
        _context.StudioRates.Add(rate);
        await _context.SaveChangesAsync();
        await _auditLog.LogAsync(currentUser.UserId, "CREATE_STUDIO_RATE", "StudioRate", rate.RateId,
            $"Published {rate.StudioType} session pricing at ₹{rate.FirstHourRate:F0}/hour.");
        StatusMessage = $"New {rate.StudioType} rate schedule is active from now.";
        await LoadAllDataAsync();
    }
}
