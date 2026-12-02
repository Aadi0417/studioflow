using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ParkEase.Core.Enums;
using ParkEase.Core.Interfaces;

namespace ParkEase.App.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly IAuthenticationService _authService;
    private readonly Func<LoginViewModel> _loginVmFactory;
    private readonly Func<LiveOperationsViewModel> _liveOpsVmFactory;
    private readonly Func<DashboardViewModel> _dashboardVmFactory;
    private readonly Func<TransactionsViewModel> _transactionsVmFactory;
    private readonly Func<CreatorHistoryViewModel> _historyVmFactory;
    private readonly Func<AdminManagementViewModel> _adminVmFactory;
    private readonly Func<AnalyticsViewModel> _analyticsVmFactory;

    [ObservableProperty]
    private ViewModelBase? _currentContent;

    [ObservableProperty]
    private bool _isAuthenticated;

    [ObservableProperty]
    private string _currentUserName = string.Empty;

    [ObservableProperty]
    private string _currentUserRole = string.Empty;

    [ObservableProperty]
    private string _currentScreenTitle = "Studio floor";

    public bool IsAdmin => _authService.CurrentUser?.Role == UserRole.Administrator;
    public string CurrentUserInitials => string.IsNullOrWhiteSpace(CurrentUserName)
        ? "SF"
        : CurrentUserName.Trim().Substring(0, 1).ToUpperInvariant();

    public MainViewModel(
        IAuthenticationService authService,
        Func<LoginViewModel> loginVmFactory,
        Func<LiveOperationsViewModel> liveOpsVmFactory,
        Func<DashboardViewModel> dashboardVmFactory,
        Func<TransactionsViewModel> transactionsVmFactory,
        Func<CreatorHistoryViewModel> historyVmFactory,
        Func<AdminManagementViewModel> adminVmFactory,
        Func<AnalyticsViewModel> analyticsVmFactory)
    {
        _authService = authService;
        _loginVmFactory = loginVmFactory;
        _liveOpsVmFactory = liveOpsVmFactory;
        _dashboardVmFactory = dashboardVmFactory;
        _transactionsVmFactory = transactionsVmFactory;
        _historyVmFactory = historyVmFactory;
        _adminVmFactory = adminVmFactory;
        _analyticsVmFactory = analyticsVmFactory;

        ShowLogin();
    }

    public void ShowLogin()
    {
        IsAuthenticated = false;
        CurrentUserName = string.Empty;
        CurrentUserRole = string.Empty;
        var loginVm = _loginVmFactory();
        loginVm.SetLoginCallback(OnLoginSuccess);
        CurrentContent = loginVm;
    }

    public void OnLoginSuccess(string username)
    {
        IsAuthenticated = true;
        CurrentUserName = _authService.CurrentUser?.DisplayName ?? username;
        OnPropertyChanged(nameof(CurrentUserInitials));
        CurrentUserRole = _authService.CurrentUser?.Role.ToString() ?? "User";
        OnPropertyChanged(nameof(IsAdmin));

        NavigateLiveOps();
    }

    [RelayCommand]
    public void NavigateLiveOps()
    {
        CurrentScreenTitle = "Studio floor";
        var vm = _liveOpsVmFactory();
        CurrentContent = vm;
        vm.RefreshDataAsync().ConfigureAwait(false);
    }

    [RelayCommand]
    public void NavigateDashboard()
    {
        CurrentScreenTitle = "Overview";
        var vm = _dashboardVmFactory();
        CurrentContent = vm;
        vm.LoadMetricsAsync().ConfigureAwait(false);
    }

    [RelayCommand]
    public void NavigateTransactions()
    {
        CurrentScreenTitle = "Payments & receipts";
        var vm = _transactionsVmFactory();
        CurrentContent = vm;
        vm.LoadTransactionsAsync().ConfigureAwait(false);
    }

    [RelayCommand]
    public void NavigateHistory()
    {
        CurrentScreenTitle = "Creator history";
        CurrentContent = _historyVmFactory();
    }

    [RelayCommand]
    public void NavigateAnalytics()
    {
        CurrentScreenTitle = "Reports & exports";
        var vm = _analyticsVmFactory();
        CurrentContent = vm;
        vm.LoadAnalyticsAsync().ConfigureAwait(false);
    }

    [RelayCommand]
    public void NavigateAdmin()
    {
        if (!IsAdmin) return;
        CurrentScreenTitle = "Studio settings";
        var vm = _adminVmFactory();
        CurrentContent = vm;
        vm.LoadAllDataAsync().ConfigureAwait(false);
    }

    [RelayCommand]
    public void Logout()
    {
        _authService.Logout();
        ShowLogin();
    }
}
