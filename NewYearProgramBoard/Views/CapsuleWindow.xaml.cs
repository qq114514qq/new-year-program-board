using System;
using Microsoft.UI.Xaml;
using NewYearProgramBoard.Helpers;
using NewYearProgramBoard.ViewModels;

namespace NewYearProgramBoard.Views;

/// <summary>
/// 常驻胶囊 A：独立 AppWindow，无边框、置顶、钉在右上角；DispatcherTimer 驱动显示节奏。
/// </summary>
public sealed partial class CapsuleWindow : Window
{
    // ====== 显示节奏常量：在手机上只改下面四个数字，push 后 CI 自动出包 ======
    private const int CycleSeconds = 60;   // 节奏周期（秒）：60 = 对齐每分钟；改 15 即为「显示10秒→收起5秒」连续循环
    private const int ShowSeconds = 10;    // 每个周期内胶囊显示的秒数
    private const int CollapseSeconds = 5; // 收起后停留的秒数（此期间只保留右上角热区，随后静默等待下一周期）
    private const int ArrowSeconds = 5;    // 显示段内前 N 秒显示「当前节目名 + 时间」，之后显示「当前节目 → 下一个节目」
    // ========================================================================

    private readonly DispatcherTimer _timer;
    private readonly WindowManager _manager;
    private readonly BoardViewModel _viewModel;

    public CapsuleWindow(WindowManager manager, BoardViewModel viewModel)
    {
        InitializeComponent();
        _manager = manager;
        _viewModel = viewModel;
        _viewModel.ProgramsChanged += (_, _) => UpdateContent(showArrow: false);

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += OnTick;
        // Window 本身不是 FrameworkElement，需在根 Border 上订阅 Loaded
        CapsuleBorder.Loaded += (_, _) =>
        {
            UpdateContent(showArrow: false);
            OnTick(this, EventArgs.Empty);
            _timer.Start();
        };
        Closed += (_, _) => _timer.Stop();
    }

    /// <summary>每秒执行：按节奏显示/收起胶囊，并刷新置顶层级。</summary>
    private void OnTick(object? sender, object e)
    {
        // 用当天总秒数对周期取模：CycleSeconds=60 时即每分钟第 0 秒开始显示
        int secondInCycle = (DateTime.Now.Minute * 60 + DateTime.Now.Second) % CycleSeconds;

        if (secondInCycle < ShowSeconds)
        {
            // 显示段：前 ArrowSeconds 秒显示「节目名 + 时间」，之后显示「当前 → 下一个」
            UpdateContent(showArrow: secondInCycle >= ArrowSeconds);
            _manager.ShowCapsule();
        }
        else if (secondInCycle < ShowSeconds + CollapseSeconds)
        {
            // 收起停留段：胶囊收起，仅保留右上角热区可点击
            _manager.HideCapsule();
        }
        else
        {
            // 静默等待下一周期（例如下一分钟的第 0 秒）
            _manager.HideCapsule();
        }

        // 白板等全屏程序可能抢置顶，每秒重新执行一次 SetWindowPos
        _manager.EnsureTopmost();
    }

    /// <summary>刷新胶囊文字：常态显示「节目名 + 时间」，切换态显示「当前 → 下一个」。</summary>
    private void UpdateContent(bool showArrow)
    {
        ClockText.Text = DateTime.Now.ToString("HH:mm:ss");

        if (_viewModel.CurrentProgram is null)
        {
            MainText.Text = "暂无节目";
            SubText.Text = "请点击右上角热区导入 programs.txt";
            MainText.FontSize = 22;
            return;
        }

        if (showArrow)
        {
            MainText.Text = $"{_viewModel.CurrentTitle}  →  {_viewModel.NextTitle}";
            SubText.Text = $"当前节目总时间 {_viewModel.CurrentTime}  ·  第 {_viewModel.CurrentIndex + 1}/{_viewModel.Programs.Count} 个";
            MainText.FontSize = 19;
        }
        else
        {
            MainText.Text = _viewModel.CurrentTitle;
            SubText.Text = $"节目总时间 {_viewModel.CurrentTime}  ·  第 {_viewModel.CurrentIndex + 1}/{_viewModel.Programs.Count} 个";
            MainText.FontSize = 22;
        }
    }
}
