using System;
using System.Diagnostics;
using Microsoft.UI.Xaml;
using NewYearProgramBoard.Helpers;
using NewYearProgramBoard.ViewModels;

namespace NewYearProgramBoard;

/// <summary>应用入口：初始化数据、创建并定位全部窗口。</summary>
public partial class App : Application
{
    private BoardViewModel? _viewModel;
    private WindowManager? _manager;

    public App()
    {
        InitializeComponent();
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            _viewModel = new BoardViewModel();
            _manager = new WindowManager(_viewModel);
            _manager.Initialize();
            MainWindow = _manager.MainWindow;
            await _viewModel.InitializeAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"启动失败：{ex}");
        }
    }
}
