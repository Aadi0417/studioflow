using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ParkEase.Core.Interfaces;

namespace ParkEase.App.ViewModels;

public partial class LoginViewModel : ViewModelBase
{
    private readonly IAuthenticationService _authService;
    private Action<string>? _onLoginSuccess;

    [ObservableProperty]
    private string _username = "admin";

    [ObservableProperty]
    private string _password = "Admin@123";

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private bool _isLoading;

    public LoginViewModel(IAuthenticationService authService)
    {
        _authService = authService;
    }

    public void SetLoginCallback(Action<string> onLoginSuccess)
    {
        _onLoginSuccess = onLoginSuccess;
    }

    [RelayCommand]
    public async Task SetAdminDemoAsync()
    {
        Username = "admin";
        await LoginDemoAsync("admin");
    }

    [RelayCommand]
    public async Task SetOperatorDemoAsync()
    {
        Username = "operator";
        await LoginDemoAsync("operator");
    }

    private async Task LoginDemoAsync(string username)
    {
        ErrorMessage = null;
        IsLoading = true;
        try
        {
            var result = await _authService.LoginDemoAsync(username);
            if (result.Success)
                _onLoginSuccess?.Invoke(result.Username ?? username);
            else
                ErrorMessage = result.ErrorMessage ?? "Could not open the demo account.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not open demo: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    public async Task LoginAsync()
    {
        ErrorMessage = null;
        IsLoading = true;

        try
        {
            var result = await _authService.LoginAsync(Username, Password);
            if (result.Success)
            {
                _onLoginSuccess?.Invoke(result.Username ?? "User");
            }
            else
            {
                ErrorMessage = result.ErrorMessage ?? "Login failed. Check username and password.";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Connection or authentication error: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }
}
