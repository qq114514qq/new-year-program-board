using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using NewYearProgramBoard.Helpers;
using NewYearProgramBoard.ViewModels;
using Windows.Storage;

namespace NewYearProgramBoard.Views;

/// <summary>节目设置页：预览、导入 .txt 文件、确认写入本地 json。</summary>
public sealed partial class ProgramSettingsPage : Page
{
    private SettingsWindow? _owner;
    private BoardViewModel? _viewModel;

    public ProgramSettingsPage()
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

        _owner = context.OwnerWindow;
        _viewModel = context.ViewModel;
        PreviewBox.Text = ProgramStore.ToRawText(_viewModel.Programs);
        StatusText.Text = $"当前配置来源：{_viewModel.SourceDescription} · 共 {_viewModel.Programs.Count} 个节目";
        ImportResultText.Text = _viewModel.ImportMessage;
    }

    /// <summary>通过 FileOpenPicker 选择 txt，必须绑定设置窗口的句柄。</summary>
    private async void OnPickFileClick(object sender, RoutedEventArgs e)
    {
        if (_owner is null)
        {
            return;
        }

        StorageFile? file = await PickerHelper.PickTxtFileAsync(_owner);
        if (file is null)
        {
            return;
        }

        PreviewBox.Text = await FileIO.ReadTextAsync(file);
        ImportResultText.Text = $"已读取 {file.Name}，请点击「导入确认」保存";
    }

    /// <summary>确认导入：解析预览区文本并写入 ApplicationData.Current.LocalFolder/programs.json。</summary>
    private async void OnConfirmClick(object sender, RoutedEventArgs e)
    {
        if (_viewModel is null)
        {
            return;
        }

        ImportResultText.Text = await _viewModel.ImportFromTextAsync(PreviewBox.Text);
        StatusText.Text = $"当前配置来源：{_viewModel.SourceDescription} · 共 {_viewModel.Programs.Count} 个节目";
    }
}
