using System;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NewYearProgramBoard.Helpers;
using NewYearProgramBoard.ViewModels;

namespace NewYearProgramBoard.Views;

/// <summary>页面导航参数：把所属窗口与共享 ViewModel 传给设置页。</summary>
public sealed record SettingsNavigationContext(
    SettingsWindow OwnerWindow, BoardViewModel ViewModel, WindowManager Manager);

/// <summary>设置窗口：NavigationView 左栏切换「节目 / 其它 / 关于」。</summary>
public sealed partial class SettingsWindow : Window
{
    private readonly WindowManager _manager;
    private readonly BoardViewModel _viewModel;

    public SettingsWindow(WindowManager manager, BoardViewModel viewModel)
    {
        InitializeComponent();
        _manager = manager;
        _viewModel = viewModel;
        Root.DataContext = viewModel;
    }

    /// <summary>供外部命令导航到指定分区：Program / Other / About。</summary>
    public void NavigateTo(string section)
    {
        NavigationViewItem? target = NavView.MenuItems
            .OfType<NavigationViewItem>()
            .FirstOrDefault(item => string.Equals(item.Tag?.ToString(), section, StringComparison.OrdinalIgnoreCase));

        NavView.SelectedItem = target ?? NavView.MenuItems[0];
    }

    private void OnSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is not NavigationViewItem item)
        {
            return;
        }

        var context = new SettingsNavigationContext(this, _viewModel, _manager);
        switch (item.Tag?.ToString())
        {
            case "Program":
                ContentFrame.Navigate(typeof(ProgramSettingsPage), context);
                break;
            case "Other":
                ContentFrame.Navigate(typeof(OtherSettingsPage), context);
                break;
            case "About":
                ContentFrame.Navigate(typeof(AboutPage), context);
                break;
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        AppWindow.Hide();
    }
}
