using System;
using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

namespace NewYearProgramBoard.Helpers;

/// <summary>
/// 所有 Win32 窗口操作集中在这里：无边框、置顶、右上角定位、居中与 DPI 换算。
/// XAML 与业务代码不直接调用 Win32。
/// </summary>
public static class WindowPositionHelper
{
    private const int GWL_STYLE = -16;
    private const uint WS_CAPTION = 0x00C00000;
    private const uint WS_THICKFRAME = 0x00040000;
    private const uint WS_SYSMENU = 0x00080000;
    private const uint WS_MINIMIZEBOX = 0x00020000;
    private const uint WS_MAXIMIZEBOX = 0x00010000;
    private const uint WS_POPUP = 0x80000000;

    private static readonly IntPtr HWND_TOPMOST = new(-1);
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_FRAMECHANGED = 0x0020;
    private const uint SWP_SHOWWINDOW = 0x0040;

    private const int SM_CXSCREEN = 0;
    private const int SM_CYSCREEN = 1;

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(
        IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    /// <summary>取 WinUI 窗口对应的 Win32 句柄。</summary>
    public static IntPtr GetHwnd(Window window)
    {
        return Win32Interop.GetWindowFromWindowId(window.AppWindow.Id);
    }

    /// <summary>去掉系统标题栏与边框，使窗口成为无边框 Win32 弹窗。</summary>
    public static void MakeBorderless(Window window)
    {
        IntPtr hwnd = GetHwnd(window);

        // Windows 10 上标题栏自定义仅部分支持，先检查再设置，避免崩溃
        if (AppWindowTitleBar.IsCustomizationSupported())
        {
            AppWindowTitleBar titleBar = window.AppWindow.TitleBar;
            titleBar.ExtendsContentIntoTitleBar = true;
            titleBar.BackgroundColor = Colors.Transparent;
            titleBar.ButtonBackgroundColor = Colors.Transparent;
            titleBar.ButtonHoverBackgroundColor = Colors.Transparent;
            titleBar.ButtonPressedBackgroundColor = Colors.Transparent;
            titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
        }

        uint style = unchecked((uint)GetWindowLong(hwnd, GWL_STYLE));
        style &= ~(WS_CAPTION | WS_THICKFRAME | WS_SYSMENU | WS_MINIMIZEBOX | WS_MAXIMIZEBOX);
        style |= WS_POPUP;
        SetWindowLong(hwnd, GWL_STYLE, unchecked((int)style));

        SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_FRAMECHANGED);
    }

    /// <summary>用 SetWindowPos 把窗口钉在屏幕右上角并置顶，尺寸单位为 DIP。</summary>
    public static void PinToTopRight(
        Window window, int rightMarginDip, int topMarginDip, int widthDip, int heightDip)
    {
        IntPtr hwnd = GetHwnd(window);
        uint dpi = GetDpiForWindow(hwnd);
        int widthPx = DipToPx(widthDip, dpi);
        int heightPx = DipToPx(heightDip, dpi);
        int x = GetSystemMetrics(SM_CXSCREEN) - widthPx - DipToPx(rightMarginDip, dpi);
        int y = DipToPx(topMarginDip, dpi);

        SetWindowPos(hwnd, HWND_TOPMOST, x, y, widthPx, heightPx,
            SWP_NOACTIVATE | SWP_SHOWWINDOW | SWP_FRAMECHANGED);
    }

    /// <summary>把窗口居中并置顶，尺寸单位为 DIP（用于设置窗口）。</summary>
    public static void CenterTopmost(Window window, int widthDip, int heightDip)
    {
        IntPtr hwnd = GetHwnd(window);
        uint dpi = GetDpiForWindow(hwnd);
        int widthPx = DipToPx(widthDip, dpi);
        int heightPx = DipToPx(heightDip, dpi);
        int x = (GetSystemMetrics(SM_CXSCREEN) - widthPx) / 2;
        int y = (GetSystemMetrics(SM_CYSCREEN) - heightPx) / 2;

        SetWindowPos(hwnd, HWND_TOPMOST, x, y, widthPx, heightPx,
            SWP_NOACTIVATE | SWP_SHOWWINDOW | SWP_FRAMECHANGED);
    }

    /// <summary>只刷新置顶层级，不改变位置和大小（用于白板抢焦点后重新置顶）。</summary>
    public static void KeepTopmost(Window window)
    {
        IntPtr hwnd = GetHwnd(window);
        SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }

    private static int DipToPx(int dip, uint dpi)
    {
        return (int)Math.Round(dip * dpi / 96.0);
    }
}
