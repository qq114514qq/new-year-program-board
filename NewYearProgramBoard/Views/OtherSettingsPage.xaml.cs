using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using NewYearProgramBoard.Helpers;
using NewYearProgramBoard.ViewModels;

namespace NewYearProgramBoard.Views;

/// <summary>其它设置页：查看配置来源、手动维持置顶与胶囊显隐。</summary>
public sealed partial class OtherSettingsPage : Page
{
    private WindowManager? _manager;
    private BoardViewModel? _viewModel;

    public OtherSettingsPage()
    {
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is not SettingsNavigationContext context)
        {
            return;
        }
        _manager = context.Manager;
        _viewModel = context.ViewModel;
        SourceText.Text = $"当前配置来源：{_viewModel.SourceDescription} · 共 {_viewModel.Programs.Count} 个节目";
    }

    private void OnRePinClick(object sender, RoutedEventArgs e)
    {
        _manager?.EnsureTopmost();
    }

    private void OnShowCapsuleClick(object sender, RoutedEventArgs e)
    {
        _manager?.ShowCapsule();
    }

    private void OnHideCapsuleClick(object sender, RoutedEventArgs e)
    {
        _manager?.HideCapsule();
    }
}
