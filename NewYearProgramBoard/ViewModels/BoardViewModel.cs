using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using NewYearProgramBoard.Helpers;
using NewYearProgramBoard.Models;

namespace NewYearProgramBoard.ViewModels;

/// <summary>全局节目单状态与命令，供胶囊、节目表面板、设置窗口共享。</summary>
public sealed class BoardViewModel : INotifyPropertyChanged
{
    private readonly ProgramStore _store = new();
    private readonly RelayCommand _nextProgramCommand;
    private int _currentIndex = -1;
    private string _sourceDescription = "尚未加载";
    private string _importMessage = string.Empty;

    public BoardViewModel()
    {
        _nextProgramCommand = new RelayCommand(MoveToNextProgram, () => Programs.Count > 0);
        OpenGeneralSettingsCommand = new RelayCommand(() => OpenSettingsRequested?.Invoke(this, "Other"));
        OpenProgramSettingsCommand = new RelayCommand(() => OpenSettingsRequested?.Invoke(this, "Program"));
    }

    public ObservableCollection<ProgramItem> Programs { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>请求打开设置窗口并切换到指定分区（Program / Other / About）。</summary>
    public event EventHandler<string>? OpenSettingsRequested;

    /// <summary>节目数据发生变化，通知胶囊立即刷新显示。</summary>
    public event EventHandler? ProgramsChanged;

    /// <summary>「设置」按钮命令：打开设置窗口的「其它」页。</summary>
    public RelayCommand OpenGeneralSettingsCommand { get; }

    /// <summary>「下一个节目」按钮命令。</summary>
    public RelayCommand NextProgramCommand => _nextProgramCommand;

    /// <summary>「节目设置」按钮命令：打开设置窗口的「节目」页。</summary>
    public RelayCommand OpenProgramSettingsCommand { get; }

    public int CurrentIndex
    {
        get => _currentIndex;
        set
        {
            if (SetProperty(ref _currentIndex, value))
            {
                OnPropertyChanged(nameof(CurrentProgram));
                OnPropertyChanged(nameof(NextProgram));
                OnPropertyChanged(nameof(CurrentTitle));
                OnPropertyChanged(nameof(CurrentTime));
                OnPropertyChanged(nameof(NextTitle));
                ProgramsChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public ProgramItem? CurrentProgram =>
        CurrentIndex >= 0 && CurrentIndex < Programs.Count ? Programs[CurrentIndex] : null;

    public ProgramItem? NextProgram =>
        CurrentIndex >= 0 && CurrentIndex + 1 < Programs.Count ? Programs[CurrentIndex + 1] : null;

    public string CurrentTitle => CurrentProgram?.Name ?? "暂无节目";

    public string CurrentTime => CurrentProgram?.TotalTimeText ?? "--:--";

    public string NextTitle => NextProgram?.Name ?? "节目结束";

    public string SourceDescription
    {
        get => _sourceDescription;
        private set => SetProperty(ref _sourceDescription, value);
    }

    public string ImportMessage
    {
        get => _importMessage;
        private set => SetProperty(ref _importMessage, value);
    }

    /// <summary>启动时加载本地 json（或默认 programs.txt）。</summary>
    public async Task InitializeAsync()
    {
        ProgramStore.LoadResult result = await _store.LoadAsync();
        Apply(result, "已加载");
    }

    /// <summary>从设置窗口导入文本并持久化。</summary>
    public async Task<string> ImportFromTextAsync(string rawText)
    {
        (var items, var errors) = ProgramStore.Parse(rawText);
        if (items.Count == 0)
        {
            ImportMessage = "未解析到有效节目，请检查 [时间][节目] 格式";
            return ImportMessage;
        }

        ProgramStore.LoadResult result = await _store.ImportAsync(
            rawText, manualImport: true, sidecarWriteUtc: null, sourceDescription: "手动导入");
        Apply(result, errors.Count == 0
            ? $"导入成功，共 {result.Items.Count} 个节目"
            : $"导入 {result.Items.Count} 个节目，忽略 {errors.Count} 行格式错误");
        return ImportMessage;
    }

    /// <summary>切换到下一个节目，播完最后一个后回到第一个。</summary>
    public void MoveToNextProgram()
    {
        if (Programs.Count == 0)
        {
            CurrentIndex = -1;
            return;
        }
        CurrentIndex = (CurrentIndex + 1) % Programs.Count;
    }

    private void Apply(ProgramStore.LoadResult result, string message)
    {
        Programs.Clear();
        foreach (ProgramItem item in result.Items)
        {
            Programs.Add(item);
        }
        CurrentIndex = Programs.Count > 0 ? 0 : -1;
        SourceDescription = result.SourceDescription;
        ImportMessage = message;
        _nextProgramCommand.RaiseCanExecuteChanged();
        ProgramsChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (Equals(field, value))
        {
            return false;
        }
        field = value;
        OnPropertyChanged(name);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
