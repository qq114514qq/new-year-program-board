using Microsoft.UI.Xaml;
using NewYearProgramBoard.Helpers;

namespace NewYearProgramBoard.Views;

/// <summary>直角热区 C：点击切换节目表面板，定位由 WindowManager 统一处理。</summary>
public sealed partial class HotspotWindow : Window
{
    private readonly WindowManager _manager;

    public HotspotWindow(WindowManager manager)
    {
        InitializeComponent();
        _manager = manager;
    }

    private void OnHotspotClick(object sender, RoutedEventArgs e)
    {
        _manager.ToggleProgramList();
    }
}
