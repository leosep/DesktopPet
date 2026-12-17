using System;
using System.Diagnostics;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;

namespace DesktopPet.Avalonia;

/// <summary>
/// Transparent, borderless, always-on-top window that renders one 48x48
/// pixel-art frame at 2x with nearest-neighbour scaling. It is a tool window,
/// so it does not appear in the dock/taskbar and does not activate on launch.
/// </summary>
internal sealed class PetWindow : Window
{
    private readonly SpriteCatalog _sprites;
    private readonly PetBrain _brain;
    private readonly DispatcherTimer _timer;
    private readonly MemoryStream _iconStream;
    private readonly WindowIcon _icon;
    private readonly TrayIcon _tray;
    private readonly ContextMenu _contextMenu;

    private readonly MenuItem _contextChase;
    private readonly MenuItem _contextFree;
    private readonly MenuItem _contextSleep;
    private readonly NativeMenuItem _trayChase;
    private readonly NativeMenuItem _trayFree;
    private readonly NativeMenuItem _traySleep;

    private long _lastTick;
    private long _lastTopmostCheck;
    private PixelRect _lastWorkingArea = new(0, 0, 1024, 768);
    private bool _mouseDown;
    private bool _dragging;
    private PixelPoint _dragStartCursor;
    private PixelPoint _dragStartWindow;

    private PetState _lastDrawnState = (PetState)(-1);
    private int _lastDrawnFrame = -1;
    private bool _lastDrawnFlip;

    public PetWindow()
    {
        SystemDecorations = SystemDecorations.None;
        CanResize = false;
        ShowInTaskbar = false;
        Topmost = true;
        ShowActivated = false;
        Focusable = false;
        Background = Brushes.Transparent;
        TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent };
        WindowStartupLocation = WindowStartupLocation.Manual;
        Title = "Desktop Pet";
        Cursor = new Cursor(StandardCursorType.Hand);

        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
        RenderOptions.SetEdgeMode(this, EdgeMode.Aliased);

        _sprites = new SpriteCatalog();

        PixelRect area = GetWorkingArea(new PixelPoint(0, 0));
        PixelPoint start = new(
            Math.Max(area.X, area.Right - PetBrain.WindowSize - 96),
            Math.Max(area.Y, area.Bottom - PetBrain.WindowSize - 24));
        PixelPoint cursor = GlobalCursor.GetPosition(this);
        _brain = new PetBrain(start, cursor, GetWorkingArea);

        _contextChase = CreateContextModeItem("Chase cursor", PetMode.Chase);
        _contextFree = CreateContextModeItem("Free roam", PetMode.FreeRoam);
        _contextSleep = CreateContextModeItem("Sleep", PetMode.Sleep);

        MenuItem groomItem = new() { Header = "Groom" };
        groomItem.Click += (_, _) => Groom();

        MenuItem sayHiItem = new() { Header = "Say hi" };
        sayHiItem.Click += (_, _) => Poke();

        MenuItem exitItem = new() { Header = "Exit" };
        exitItem.Click += (_, _) => Close();

        _contextMenu = new ContextMenu();
        _contextMenu.Items.Add(_contextChase);
        _contextMenu.Items.Add(_contextFree);
        _contextMenu.Items.Add(_contextSleep);
        _contextMenu.Items.Add(new Separator());
        _contextMenu.Items.Add(groomItem);
        _contextMenu.Items.Add(sayHiItem);
        _contextMenu.Items.Add(new Separator());
        _contextMenu.Items.Add(exitItem);
        ContextMenu = _contextMenu;

        _trayChase = CreateTrayModeItem("Chase cursor", PetMode.Chase);
        _trayFree = CreateTrayModeItem("Free roam", PetMode.FreeRoam);
        _traySleep = CreateTrayModeItem("Sleep", PetMode.Sleep);

        NativeMenuItem trayGroom = new("Groom");
        trayGroom.Click += (_, _) => Groom();

        NativeMenuItem traySayHi = new("Say hi");
        traySayHi.Click += (_, _) => Poke();

        NativeMenuItem trayExit = new("Exit");
        trayExit.Click += (_, _) => Close();

        NativeMenu trayMenu = new();
        trayMenu.Items.Add(_trayChase);
        trayMenu.Items.Add(_trayFree);
        trayMenu.Items.Add(_traySleep);
        trayMenu.Items.Add(new NativeMenuItemSeparator());
        trayMenu.Items.Add(trayGroom);
        trayMenu.Items.Add(traySayHi);
        trayMenu.Items.Add(new NativeMenuItemSeparator());
        trayMenu.Items.Add(trayExit);

        byte[] iconPng = SpriteFactory.CreateTrayIconPng();
        _iconStream = new MemoryStream(iconPng);
        _icon = new WindowIcon(_iconStream);

        _tray = new TrayIcon
        {
            Icon = _icon,
            ToolTipText = "Desktop Pet",
            Menu = trayMenu,
            IsVisible = true
        };

        if (Application.Current is not null)
        {
            TrayIcon.SetIcons(Application.Current, new TrayIcons { _tray });
        }

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(50)
        };
        _timer.Tick += TimerOnTick;

        SyncMenuChecks();
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);

        UpdateWindowScale();
        Position = _brain.Location;
        ScalingChanged += (_, _) =>
        {
            UpdateWindowScale();
            InvalidateVisual();
        };

        if (OperatingSystem.IsWindows() && TryGetPlatformHandle() is { } handle)
        {
            WindowsNative.MakeNoActivate(handle.Handle);
            WindowsNative.SetTopmost(handle.Handle);
        }

        _lastTick = Stopwatch.GetTimestamp();
        _timer.Start();
    }

    protected override void OnClosed(EventArgs e)
    {
        _timer.Stop();
        _tray.IsVisible = false;
        _tray.Dispose();
        _sprites.Dispose();
        _iconStream.Dispose();
        base.OnClosed(e);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        AnimationClip clip = _sprites.Get(_brain.State);
        int frameIndex = (int)(_brain.AnimationTime / clip.FrameSeconds);
        WriteableBitmap frame = clip.GetFrame(frameIndex, _brain.Flip);

        context.DrawImage(frame, new Rect(0, 0, Bounds.Width, Bounds.Height));
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        PointerPoint point = e.GetCurrentPoint(this);
        if (point.Properties.IsRightButtonPressed)
        {
            _contextMenu.Open(this);
            e.Handled = true;
            return;
        }

        if (!point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        _mouseDown = true;
        _dragging = false;
        _dragStartCursor = GlobalCursor.GetPosition(this);
        _dragStartWindow = Position;
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);

        Point local = e.GetPosition(this);
        double scale = RenderScaling > 0 ? RenderScaling : 1.0;
        GlobalCursor.SetFallback(new PixelPoint(
            Position.X + (int)Math.Round(local.X * scale),
            Position.Y + (int)Math.Round(local.Y * scale)));

        if (!_mouseDown)
        {
            return;
        }

        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            // The button was released while another window had the input.
            CancelPress();
            return;
        }

        PixelPoint cursor = GlobalCursor.GetPosition(this);
        int dx = cursor.X - _dragStartCursor.X;
        int dy = cursor.Y - _dragStartCursor.Y;

        if (!_dragging && Math.Abs(dx) + Math.Abs(dy) >= 4)
        {
            _dragging = true;
            _brain.SetDragging(true);
        }

        if (_dragging)
        {
            Position = new PixelPoint(_dragStartWindow.X + dx, _dragStartWindow.Y + dy);
            _brain.SyncLocation(Position, clamp: false);
            e.Handled = true;
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);

        if (e.InitialPressMouseButton != MouseButton.Left || !_mouseDown)
        {
            return;
        }

        _mouseDown = false;
        e.Pointer.Capture(null);

        if (_dragging)
        {
            EndDrag();
        }
        else
        {
            _brain.Poke();
        }

        SyncMenuChecks();
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);

        // Raised after a normal release too, when there is nothing to cancel.
        CancelPress();
    }

    /// <summary>
    /// Ends a press whose release never arrived (app switch, lock screen,
    /// system prompt). Without this the cat would stay frozen in mid-drag.
    /// </summary>
    private void CancelPress()
    {
        _mouseDown = false;

        if (_dragging)
        {
            EndDrag();
            SyncMenuChecks();
        }
    }

    private void EndDrag()
    {
        _dragging = false;
        _brain.SyncLocation(Position, clamp: true);
        _brain.SetDragging(false);
        Position = _brain.Location;
    }

    private void TimerOnTick(object? sender, EventArgs e)
    {
        try
        {
            Tick();
        }
        catch (Exception exception)
        {
            // An exception that escapes a DispatcherTimer handler stops the
            // timer, which would leave the cat frozen on screen.
            ErrorLog.Write("Tick failed", exception);
        }
    }

    private void Tick()
    {
        long now = Stopwatch.GetTimestamp();
        double elapsed = (now - _lastTick) / (double)Stopwatch.Frequency;
        _lastTick = now;

        if (elapsed <= 0.0 || elapsed > 0.5)
        {
            elapsed = _timer.Interval.TotalSeconds;
        }

        if (OperatingSystem.IsWindows() &&
            Stopwatch.GetElapsedTime(_lastTopmostCheck, now).TotalSeconds > 2.0 &&
            TryGetPlatformHandle() is { } handle)
        {
            _lastTopmostCheck = now;
            WindowsNative.EnsureTopmost(handle.Handle);
        }

        _brain.Update(GlobalCursor.GetPosition(this), elapsed);

        if (!_dragging)
        {
            PixelPoint location = _brain.Location;
            if (Position != location)
            {
                Position = location;
            }
        }

        int desiredInterval = _brain.State == PetState.Sleep ? 150 : 50;
        if (Math.Abs(_timer.Interval.TotalMilliseconds - desiredInterval) > 1.0)
        {
            _timer.Interval = TimeSpan.FromMilliseconds(desiredInterval);
        }

        AnimationClip clip = _sprites.Get(_brain.State);
        int frameIndex = (int)(_brain.AnimationTime / clip.FrameSeconds);

        if (frameIndex != _lastDrawnFrame ||
            _brain.State != _lastDrawnState ||
            _brain.Flip != _lastDrawnFlip)
        {
            _lastDrawnFrame = frameIndex;
            _lastDrawnState = _brain.State;
            _lastDrawnFlip = _brain.Flip;
            InvalidateVisual();
        }
    }

    private void UpdateWindowScale()
    {
        double scale = RenderScaling;
        if (scale <= 0.0)
        {
            scale = 1.0;
        }

        Width = PetBrain.WindowSize / scale;
        Height = PetBrain.WindowSize / scale;
    }

    private MenuItem CreateContextModeItem(string header, PetMode mode)
    {
        MenuItem item = new()
        {
            Header = header,
            ToggleType = MenuItemToggleType.CheckBox
        };
        item.Click += (_, _) => SetMode(mode);
        return item;
    }

    private NativeMenuItem CreateTrayModeItem(string header, PetMode mode)
    {
        NativeMenuItem item = new(header)
        {
            ToggleType = NativeMenuItemToggleType.CheckBox
        };
        item.Click += (_, _) => SetMode(mode);
        return item;
    }

    private void SetMode(PetMode mode)
    {
        _brain.SetMode(mode);
        SyncMenuChecks();
        InvalidateVisual();
    }

    private void Poke()
    {
        _brain.Poke();
        SyncMenuChecks();
        InvalidateVisual();
    }

    private void Groom()
    {
        _brain.RequestGroom();
        SyncMenuChecks();
        InvalidateVisual();
    }

    private void SyncMenuChecks()
    {
        bool chase = _brain.Mode == PetMode.Chase;
        bool free = _brain.Mode == PetMode.FreeRoam;
        bool sleep = _brain.Mode == PetMode.Sleep;

        _contextChase.IsChecked = chase;
        _contextFree.IsChecked = free;
        _contextSleep.IsChecked = sleep;

        _trayChase.IsChecked = chase;
        _trayFree.IsChecked = free;
        _traySleep.IsChecked = sleep;
    }

    private PixelRect GetWorkingArea(PixelPoint point)
    {
        try
        {
            Screens screens = Screens;
            if (screens.ScreenCount > 0)
            {
                Screen? screen = screens.ScreenFromPoint(point) ?? screens.Primary;
                if (screen is not null)
                {
                    _lastWorkingArea = screen.WorkingArea;
                }
            }
        }
        catch
        {
            // The window manager may not expose screens before the first show
            // or while displays are being reconfigured.
        }

        return _lastWorkingArea;
    }
}
