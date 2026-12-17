using System;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;

namespace DesktopPet.Avalonia;

/// <summary>
/// Reads the global pointer position without requiring the window to have
/// focus. Windows and macOS each need a different system call; other systems
/// fall back to the last position seen by the window.
/// </summary>
internal static class GlobalCursor
{
    private static PixelPoint _fallback;

    public static PixelPoint GetPosition(Window window)
    {
        if (OperatingSystem.IsWindows())
        {
            if (WindowsNative.TryGetCursorPosition(out PixelPoint point))
            {
                _fallback = point;
                return point;
            }
        }
        else if (OperatingSystem.IsMacOS())
        {
            if (MacNative.TryGetCursorPosition(window, out PixelPoint point))
            {
                _fallback = point;
                return point;
            }
        }

        return _fallback;
    }

    public static void SetFallback(PixelPoint point)
    {
        _fallback = point;
    }
}

internal static class WindowsNative
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out Point point);

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr window, int index);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr window, int index, int newValue);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        IntPtr window,
        IntPtr insertAfter,
        int x,
        int y,
        int width,
        int height,
        uint flags);

    private const int GwlExStyle = -20;
    private const int WsExTopmost = 0x00000008;
    private const int WsExToolWindow = 0x00000080;
    private const int WsExNoActivate = 0x08000000;

    private static readonly IntPtr HwndTopmost = new(-1);

    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpShowWindow = 0x0040;

    public static void MakeNoActivate(IntPtr window)
    {
        int style = GetWindowLong(window, GwlExStyle);
        SetWindowLong(window, GwlExStyle, style | WsExNoActivate | WsExToolWindow);
    }

    public static void SetTopmost(IntPtr window)
    {
        SetWindowPos(
            window,
            HwndTopmost,
            0,
            0,
            0,
            0,
            SwpNoMove | SwpNoSize | SwpNoActivate | SwpShowWindow);
    }

    /// <summary>
    /// Restores the topmost style if another program removed it. Does nothing
    /// otherwise, so the pet never fights with other topmost windows.
    /// </summary>
    public static void EnsureTopmost(IntPtr window)
    {
        if ((GetWindowLong(window, GwlExStyle) & WsExTopmost) == 0)
        {
            SetTopmost(window);
        }
    }

    public static bool TryGetCursorPosition(out PixelPoint point)
    {
        if (GetCursorPos(out Point native))
        {
            point = new PixelPoint(native.X, native.Y);
            return true;
        }

        point = default;
        return false;
    }
}

internal static class MacNative
{
    [StructLayout(LayoutKind.Sequential)]
    private struct CGPoint
    {
        public double X;
        public double Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CGSize
    {
        public double Width;
        public double Height;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CGRect
    {
        public CGPoint Origin;
        public CGSize Size;
    }

    [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
    private static extern IntPtr CGEventCreate(IntPtr source);

    [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
    private static extern CGPoint CGEventGetLocation(IntPtr @event);

    [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
    private static extern uint CGMainDisplayID();

    [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
    private static extern CGRect CGDisplayBounds(uint display);

    [DllImport("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation")]
    private static extern void CFRelease(IntPtr value);

    public static bool TryGetCursorPosition(Window window, out PixelPoint point)
    {
        point = default;
        IntPtr eventRef = CGEventCreate(IntPtr.Zero);
        if (eventRef == IntPtr.Zero)
        {
            return false;
        }

        try
        {
            CGPoint location = CGEventGetLocation(eventRef);
            CGRect mainBounds = CGDisplayBounds(CGMainDisplayID());
            double logicalWidth = mainBounds.Size.Width;

            // Avalonia may report screens in physical pixels (Retina) or in
            // logical points. Compare both widths so the cursor is converted
            // to whichever coordinate space the window manager uses.
            double avaloniaWidth = window.Screens.Primary?.Bounds.Width ?? logicalWidth;
            double scale = logicalWidth > 0.0 ? avaloniaWidth / logicalWidth : 1.0;

            point = new PixelPoint(
                (int)Math.Round(location.X * scale),
                (int)Math.Round(location.Y * scale));
            return true;
        }
        finally
        {
            CFRelease(eventRef);
        }
    }
}
