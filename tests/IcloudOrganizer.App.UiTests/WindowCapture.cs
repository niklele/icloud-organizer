using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace IcloudOrganizer.App.UiTests;

/// <summary>
/// Captures a window with PrintWindow, which asks the window to render itself.
/// </summary>
internal static partial class WindowCapture
{
    private const uint PwRenderFullContent = 2;

    public static void SaveToPng(IntPtr hwnd, string path)
    {
        if (!GetWindowRect(hwnd, out var rect))
        {
            throw new InvalidOperationException("Could not read the window's bounds.");
        }

        using var bitmap = new Bitmap(rect.Right - rect.Left, rect.Bottom - rect.Top, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            var hdc = graphics.GetHdc();
            try
            {
                if (!PrintWindow(hwnd, hdc, PwRenderFullContent))
                {
                    throw new InvalidOperationException("PrintWindow failed.");
                }
            }
            finally
            {
                graphics.ReleaseHdc(hdc);
            }
        }

        bitmap.Save(path, ImageFormat.Png);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(IntPtr hwnd, out Rect rect);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);
}
