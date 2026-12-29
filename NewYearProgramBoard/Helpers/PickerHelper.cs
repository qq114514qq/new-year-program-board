using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace NewYearProgramBoard.Helpers;

/// <summary>文件选择器封装：未打包应用必须用 InitializeWithWindow 绑定所属窗口句柄。</summary>
public static class PickerHelper
{
    public static async Task<StorageFile?> PickTxtFileAsync(Window owner)
    {
        var picker = new FileOpenPicker
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary
        };
        picker.FileTypeFilter.Add(".txt");

        // 关键：把选择器绑定到调用它的窗口，否则未打包 WinUI 3 应用会抛异常
        IntPtr hwnd = WindowPositionHelper.GetHwnd(owner);
        InitializeWithWindow.Initialize(picker, hwnd);

        return await picker.PickSingleFileAsync();
    }
}
