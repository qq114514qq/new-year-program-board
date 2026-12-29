using Microsoft.UI.Xaml;
using NewYearProgramBoard.Helpers;
using NewYearProgramBoard.ViewModels;

namespace NewYearProgramBoard.Views;

/// <summary>节目表面板：由右上角热区 C 唤出/收起。</summary>
public sealed partial class ProgramListWindow : Window
{
    private readonly WindowManager _manager;
    private readonly BoardViewModel _viewModel;

    public ProgramListWindow(WindowManager manager, BoardViewModel viewModel)
    {
        InitializeComponent();
        _manager = manager;
        _viewModel = viewModel;
        Root.DataContext = viewModel;
        _viewModel.ProgramsChanged += (_, _) => UpdateHint();
        // Window 本身不是 FrameworkElement，需在根 Grid 上订阅 Loaded
        Root.Loaded += (_, _) => UpdateHint();
    }

    private void UpdateHint()
    {
        CurrentHintText.Text = _viewModel.CurrentProgram is null
            ? "暂无节目，请点击「节目设置」导入"
            : $"当前第 {_viewModel.CurrentIndex + 1}/{_viewModel.Programs.Count} 个：{_viewModel.CurrentTitle}（{_viewModel.CurrentTime}）";
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        _manager.ToggleProgramList();
    }
}
