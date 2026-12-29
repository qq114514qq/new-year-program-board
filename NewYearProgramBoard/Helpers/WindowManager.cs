using System;
using NewYearProgramBoard.ViewModels;
using NewYearProgramBoard.Views;
using Microsoft.UI.Xaml;

namespace NewYearProgramBoard.Helpers;

/// <summary>
/// 统一管理多个 AppWindow 的创建、定位、显示与置顶，避免多窗口逻辑散落在 XAML 中。
/// </summary>
public sealed class WindowManager
{
    // ====== 右上角布局常量（单位 DIP，按草图微调只改这里）======
    private const int EdgeMarginDip = 16;      // 距屏幕右/上边缘的间距
    private const int HotspotSizeDip = 48;     // 直角热区 C 的边长
    private const int GapDip = 8;              // 各窗口之间的间距
    private const int CapsuleWidthDip = 460;   // 常驻胶囊 A 宽度
    private const int CapsuleHeightDip = 76;   // 常驻胶囊 A 高度
    private const int ListWidthDip = 440;      // 节目表面板宽度
    private const int ListHeightDip = 560;     // 节目表面板高度
    private const int SettingsWidthDip = 960;  // 设置窗口宽度
    private const int SettingsHeightDip = 640; // 设置窗口高度
    // ==========================================================

    private readonly BoardViewModel _viewModel;
    private HotspotWindow? _hotspot;
    private CapsuleWindow? _capsule;
    private ProgramListWindow? _programList;
    private SettingsWindow? _settings;
    private bool _listVisible;

    public WindowManager(BoardViewModel viewModel)
    {
        _viewModel = viewModel;
        _viewModel.OpenSettingsRequested += OnOpenSettingsRequested;
    }

    /// <summary>WinUI 3 要求的主窗口：这里用常驻右上角热区承载。</summary>
    public Window MainWindow => _hotspot ?? throw new InvalidOperationException("请先调用 Initialize");

    public SettingsWindow? SettingsWindow => _settings;

    /// <summary>创建并定位全部窗口；节目表面板初始隐藏。</summary>
    public void Initialize()
    {
        // 热区 C：紧贴右上角，近全透明，常驻可点
        _hotspot = new HotspotWindow(this);
        _hotspot.Activate();
        WindowPositionHelper.MakeBorderless(_hotspot);
        WindowPositionHelper.PinToTopRight(_hotspot, EdgeMarginDip, EdgeMarginDip, HotspotSizeDip, HotspotSizeDip);

        // 胶囊 A：热区左侧同一行，始终置顶，由自身定时器控制显示/收起
        _capsule = new CapsuleWindow(this, _viewModel);
        _capsule.Activate();
        WindowPositionHelper.MakeBorderless(_capsule);
        WindowPositionHelper.PinToTopRight(_capsule,
            EdgeMarginDip + HotspotSizeDip + GapDip, EdgeMarginDip, CapsuleWidthDip, CapsuleHeightDip);

        // 节目表面板：热区正下方，初始隐藏
        _programList = new ProgramListWindow(this, _viewModel);
        _programList.Activate();
        WindowPositionHelper.MakeBorderless(_programList);
        WindowPositionHelper.PinToTopRight(_programList,
            EdgeMarginDip, EdgeMarginDip + HotspotSizeDip + GapDip, ListWidthDip, ListHeightDip);
        _programList.AppWindow.Hide();
        _listVisible = false;
    }

    /// <summary>热区点击：切换节目表面板显示。</summary>
    public void ToggleProgramList()
    {
        if (_programList is null)
        {
            return;
        }

        _listVisible = !_listVisible;
        if (_listVisible)
        {
            WindowPositionHelper.PinToTopRight(_programList,
                EdgeMarginDip, EdgeMarginDip + HotspotSizeDip + GapDip, ListWidthDip, ListHeightDip);
            _programList.AppWindow.Show();
        }
        else
        {
            _programList.AppWindow.Hide();
        }
    }

    /// <summary>胶囊按节奏显示。</summary>
    public void ShowCapsule() => _capsule?.AppWindow.Show();

    /// <summary>胶囊按节奏收起。</summary>
    public void HideCapsule() => _capsule?.AppWindow.Hide();

    /// <summary>打开或切换到设置窗口的指定分区（Program / Other / About）。</summary>
    public void OpenSettings(string section)
    {
        if (_settings is null)
        {
            _settings = new SettingsWindow(this, _viewModel);
            _settings.Activate();
            WindowPositionHelper.MakeBorderless(_settings);
            WindowPositionHelper.CenterTopmost(_settings, SettingsWidthDip, SettingsHeightDip);
            // 点关闭按钮时隐藏而不是销毁，保证设置状态与窗口句柄稳定
            _settings.AppWindow.Closing += (_, args) =>
            {
                args.Cancel = true;
                _settings.AppWindow.Hide();
            };
        }
        else
        {
            WindowPositionHelper.CenterTopmost(_settings, SettingsWidthDip, SettingsHeightDip);
            _settings.AppWindow.Show();
        }

        _settings.NavigateTo(section);
    }

    /// <summary>每秒由胶囊定时器调用，防止希沃白板等全屏应用抢走置顶。</summary>
    public void EnsureTopmost()
    {
        if (_hotspot is not null)
        {
            WindowPositionHelper.KeepTopmost(_hotspot);
        }
        if (_capsule is not null && _capsule.AppWindow.IsVisible)
        {
            WindowPositionHelper.KeepTopmost(_capsule);
        }
        if (_listVisible && _programList is not null)
        {
            WindowPositionHelper.KeepTopmost(_programList);
        }
        if (_settings is not null && _settings.AppWindow.IsVisible)
        {
            WindowPositionHelper.KeepTopmost(_settings);
        }
    }

    private void OnOpenSettingsRequested(object? sender, string section)
    {
        OpenSettings(section);
    }
}
