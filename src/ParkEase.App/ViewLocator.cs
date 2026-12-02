using System;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using CommunityToolkit.Mvvm.ComponentModel;
using ParkEase.App.ViewModels;
using ParkEase.App.Views;

namespace ParkEase.App;

public class ViewLocator : IDataTemplate
{
    public Control? Build(object? param)
    {
        if (param is null)
            return null;

        return param switch
        {
            LoginViewModel => new LoginView(),
            LiveOperationsViewModel => new LiveOperationsView(),
            DashboardViewModel => new DashboardView(),
            TransactionsViewModel => new TransactionsView(),
            CreatorHistoryViewModel => new CreatorHistoryView(),
            AdminManagementViewModel => new AdminManagementView(),
            AnalyticsViewModel => new AnalyticsView(),
            _ => new TextBlock { Text = "Not Found: " + param.GetType().Name }
        };
    }

    public bool Match(object? data)
    {
        return data is ObservableObject;
    }
}
