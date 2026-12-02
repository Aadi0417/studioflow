using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using ParkEase.Core.DTOs;
using ParkEase.Core.Entities;
using ParkEase.Data;

namespace ParkEase.App.ViewModels;

public partial class TransactionsViewModel : ViewModelBase
{
    private readonly ParkEaseDbContext _context;

    [ObservableProperty]
    private ObservableCollection<Payment> _transactions = new();

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private PaymentReceiptDto? _selectedReceipt;

    [ObservableProperty]
    private bool _isReceiptOpen;

    public TransactionsViewModel(ParkEaseDbContext context)
    {
        _context = context;
    }

    [RelayCommand]
    public async Task LoadTransactionsAsync()
    {
        var query = _context.Payments
            .Include(p => p.Session)
                .ThenInclude(s => s!.StudioClient)
            .Include(p => p.Session)
                .ThenInclude(s => s!.Room)
            .Include(p => p.RecordedByUser)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(SearchQuery))
        {
            string term = SearchQuery.Trim().ToUpperInvariant();
            query = query.Where(p => p.TransactionCode.Contains(term) ||
                                     p.Session!.StudioClient!.ClientName.Contains(term));
        }

        var list = await query.OrderByDescending(p => p.PaidAt).Take(50).ToListAsync();
        Transactions = new ObservableCollection<Payment>(list);
    }

    [RelayCommand]
    public void ViewReceipt(Payment? payment)
    {
        if (payment == null) return;

        SelectedReceipt = new PaymentReceiptDto
        {
            FacilityName = "StudioFlow Creator Studio Facility",
            TransactionCode = payment.TransactionCode,
            SessionId = payment.SessionId,
            ClientName = payment.Session?.StudioClient?.ClientName ?? "N/A",
            StudioType = payment.Session?.StudioClient?.StudioType ?? Core.Enums.StudioType.Audio,
            RoomCode = payment.Session?.Room?.RoomCode ?? "N/A",
            StartedAt = payment.Session?.StartedAt ?? DateTime.UtcNow,
            EndedAt = payment.Session?.EndedAt ?? DateTime.UtcNow,
            Duration = (payment.Session?.EndedAt ?? DateTime.UtcNow) - (payment.Session?.StartedAt ?? DateTime.UtcNow),
            Amount = payment.Amount,
            PaymentMethod = payment.PaymentMethod,
            PaidAt = payment.PaidAt ?? DateTime.UtcNow,
            OperatorName = payment.RecordedByUser?.DisplayName ?? "Operator"
        };
        IsReceiptOpen = true;
    }

    [RelayCommand]
    public void CloseReceipt()
    {
        IsReceiptOpen = false;
        SelectedReceipt = null;
    }
}
