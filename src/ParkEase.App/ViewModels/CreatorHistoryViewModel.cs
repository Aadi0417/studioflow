using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using ParkEase.Core.Entities;
using ParkEase.Data;

namespace ParkEase.App.ViewModels;

public partial class CreatorHistoryViewModel : ViewModelBase
{
    private readonly ParkEaseDbContext _context;

    [ObservableProperty]
    private string _searchClientName = string.Empty;

    [ObservableProperty]
    private StudioClient? _selectedClient;

    [ObservableProperty]
    private ObservableCollection<StudioSession> _clientSessions = new();

    [ObservableProperty]
    private string? _message;

    public CreatorHistoryViewModel(ParkEaseDbContext context)
    {
        _context = context;
    }

    [RelayCommand]
    public async Task SearchHistoryAsync()
    {
        Message = null;
        SelectedClient = null;
        ClientSessions.Clear();

        if (string.IsNullOrWhiteSpace(SearchClientName))
        {
            Message = "Enter client team name to search.";
            return;
        }

        string normalized = SearchClientName.Trim();
        var client = await _context.StudioClients.FirstOrDefaultAsync(v => v.ClientName.ToUpper() == normalized.ToUpper());

        if (client == null)
        {
            Message = $"No client records found for '{normalized}'.";
            return;
        }

        SelectedClient = client;

        var sessions = await _context.StudioSessions
            .Include(s => s.Room)
            .Include(s => s.CreatedByUser)
            .Include(s => s.ClosedByUser)
            .Where(s => s.ClientId == client.ClientId)
            .OrderByDescending(s => s.StartedAt)
            .ToListAsync();

        ClientSessions = new ObservableCollection<StudioSession>(sessions);
    }
}
