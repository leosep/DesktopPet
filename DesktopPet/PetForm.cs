using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace DesktopPet;

/// <summary>
/// Transparent, borderless, always-on-top WinForms window that renders one
/// 48x48 pixel-art frame at 2x with nearest-neighbour scaling. It never takes
/// focus away from normal applications (WS_EX_NOACTIVATE + TOOLWINDOW).
/// </summary>
internal sealed class PetForm : Form
{
    private static readonly Color TransparentColor = Color.Fuchsia;

    private readonly SpriteCatalog _sprites;
    private readonly PetBrain _brain;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _chaseItem;
    private readonly ToolStripMenuItem _freeItem;
    private readonly ToolStripMenuItem _sleepItem;
    private readonly Icon _appIcon;

    private long _lastTickMs;
    private bool _mouseDown;
    private bool _dragging;
    private Point _dragStartCursor;
    private Point _dragStartWindow;
    private PetState _lastDrawnState = (PetState)(-1);
    private int _lastDrawnFrame = -1;
    private bool _lastDrawnFlip;
    private Point _lastDrawnLocation = new(int.MinValue, int.MinValue);
    private Point _lastCursor;
    private long _lastTopmostCheckMs;
    private long _shownAtMs;
    private bool _trimmedWorkingSet;

    public PetForm()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer,
            true);
        SetStyle(ControlStyles.Selectable, false);

        DoubleBuffered = true;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        MinimizeBox = false;
        MaximizeBox = false;
        ControlBox = false;
        Text = "Desktop Pet";
        BackColor = TransparentColor;
        TransparencyKey = TransparentColor;
        ClientSize = new Size(PetBrain.WindowSize, PetBrain.WindowSize);
        Cursor = Cursors.Hand;

        _sprites = new SpriteCatalog();

        Rectangle area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1024, 768);
        Point start = new(
            Math.Max(area.Left, area.Right - PetBrain.WindowSize - 96),
            Math.Max(area.Top, area.Bottom - PetBrain.WindowSize - 24));
        _brain = new PetBrain(start, GetCursorPosition());
        Location = _brain.Location;

        _chaseItem = new ToolStripMenuItem("Chase cursor");
        _freeItem = new ToolStripMenuItem("Free roam");
        _sleepItem = new ToolStripMenuItem("Sleep");
        ToolStripMenuItem groomItem = new ToolStripMenuItem("Groom");
        ToolStripMenuItem exitItem = new ToolStripMenuItem("Exit");

        _chaseItem.Click += ChaseItemOnClick;
        _freeItem.Click += FreeItemOnClick;
        _sleepItem.Click += SleepItemOnClick;
        groomItem.Click += GroomItemOnClick;
        exitItem.Click += ExitItemOnClick;

        _menu = new ContextMenuStrip
        {
            ShowImageMargin = false,
            ShowCheckMargin = true,
            RenderMode = ToolStripRenderMode.System
        };
        _menu.Items.Add(_chaseItem);
        _menu.Items.Add(_freeItem);
        _menu.Items.Add(_sleepItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(groomItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(exitItem);

        _appIcon = SpriteFactory.CreateTrayIcon();
        _notifyIcon = new NotifyIcon
        {
            Icon = _appIcon,
            Text = "Desktop Pet - right-click for options",
            Visible = true,
            ContextMenuStrip = _menu
        };
        _notifyIcon.DoubleClick += NotifyIconOnDoubleClick;

        _timer = new System.Windows.Forms.Timer
        {
            Interval = 50
        };
        _timer.Tick += TimerOnTick;

        SyncMenuChecks();

        // Sprite generation allocates a number of temporary GDI+ objects.
        // One forced collection keeps the idle footprint as small as possible.
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams parameters = base.CreateParams;
            parameters.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
            return parameters;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        int exStyle = NativeMethods.GetWindowLong(Handle, NativeMethods.GWL_EXSTYLE);
        exStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
        NativeMethods.SetWindowLong(Handle, NativeMethods.GWL_EXSTYLE, exStyle);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Location = _brain.Location;
        _lastTickMs = Environment.TickCount64;
        _shownAtMs = _lastTickMs;
        _timer.Start();
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == NativeMethods.WM_MOUSEACTIVATE)
        {
            message.Result = (IntPtr)NativeMethods.MA_NOACTIVATE;
            return;
        }

        base.WndProc(ref message);
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        // The sprite is always drawn at 96x96 physical pixels, so ignore the
        // size and position Windows suggests for the new monitor.
        e.Cancel = true;
        base.OnDpiChanged(e);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(TransparentColor);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        AnimationClip clip = _sprites.Get(_brain.State);
        int frameIndex = (int)(_brain.AnimationTime / clip.FrameSeconds);
        Bitmap frame = clip.GetFrame(frameIndex, _brain.Flip);

        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.None;
        graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
        graphics.PixelOffsetMode = PixelOffsetMode.Half;
        graphics.CompositingMode = CompositingMode.SourceOver;
        graphics.CompositingQuality = CompositingQuality.HighSpeed;

        graphics.DrawImage(
            frame,
            new Rectangle(0, 0, PetBrain.WindowSize, PetBrain.WindowSize),
            0,
            0,
            SpriteFactory.SourceSize,
            SpriteFactory.SourceSize,
            GraphicsUnit.Pixel);
    }

    private void TimerOnTick(object? sender, EventArgs e)
    {
        long now = Environment.TickCount64;
        double elapsed = (now - _lastTickMs) / 1000.0;
        _lastTickMs = now;

        if (!_trimmedWorkingSet && now - _shownAtMs > 2500)
        {
            _trimmedWorkingSet = true;
            NativeMethods.EmptyWorkingSet(NativeMethods.GetCurrentProcess());
        }

        if (elapsed <= 0.0 || elapsed > 0.5)
        {
            elapsed = _timer.Interval / 1000.0;
        }

        if (now - _lastTopmostCheckMs > 2000)
        {
            _lastTopmostCheckMs = now;
            NativeMethods.EnsureTopmost(Handle);
        }

        _brain.Update(GetCursorPosition(), elapsed);

        if (!_dragging)
        {
            Point location = _brain.Location;
            if (Location != location)
            {
                Location = location;
            }
        }

        int desiredInterval = _brain.State == PetState.Sleep ? 150 : 50;
        if (_timer.Interval != desiredInterval)
        {
            _timer.Interval = desiredInterval;
        }

        AnimationClip clip = _sprites.Get(_brain.State);
        int frameIndex = (int)(_brain.AnimationTime / clip.FrameSeconds);
        Point currentLocation = Location;

        if (frameIndex != _lastDrawnFrame ||
            _brain.State != _lastDrawnState ||
            _brain.Flip != _lastDrawnFlip ||
            currentLocation != _lastDrawnLocation)
        {
            _lastDrawnFrame = frameIndex;
            _lastDrawnState = _brain.State;
            _lastDrawnFlip = _brain.Flip;
            _lastDrawnLocation = currentLocation;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);

        if (e.Button == MouseButtons.Left)
        {
            _mouseDown = true;
            _dragging = false;
            _dragStartCursor = GetCursorPosition();
            _dragStartWindow = Location;
            Capture = true;
        }
        else if (e.Button == MouseButtons.Right)
        {
            _menu.Show(Cursor.Position);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (!_mouseDown)
        {
            return;
        }

        if ((e.Button & MouseButtons.Left) == 0)
        {
            // The button was released while another window had the input.
            CancelPress();
            return;
        }

        Point cursor = GetCursorPosition();
        Point delta = new(cursor.X - _dragStartCursor.X, cursor.Y - _dragStartCursor.Y);

        if (!_dragging && Math.Abs(delta.X) + Math.Abs(delta.Y) >= 4)
        {
            _dragging = true;
            _brain.SetDragging(true);
        }

        if (_dragging)
        {
            Location = new Point(_dragStartWindow.X + delta.X, _dragStartWindow.Y + delta.Y);
            _brain.SyncLocation(Location, clamp: false);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);

        if (e.Button != MouseButtons.Left || !_mouseDown)
        {
            return;
        }

        _mouseDown = false;
        Capture = false;

        if (_dragging)
        {
            EndDrag();
        }
        else
        {
            _brain.Poke();
        }

        SyncMenuChecks();
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);

        // Raised after a normal release too, when there is nothing to cancel.
        if (!Capture)
        {
            CancelPress();
        }
    }

    /// <summary>
    /// Ends a press whose mouse-up never arrived (Alt+Tab, the lock screen, a
    /// UAC prompt). Without this the cat would stay frozen in mid-drag.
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
        _brain.SyncLocation(Location, clamp: true);
        _brain.SetDragging(false);
        Location = _brain.Location;
    }

    /// <summary>
    /// Reads the cursor, keeping the last known position when Windows denies
    /// access to it (for example while the session is locked).
    /// </summary>
    private Point GetCursorPosition()
    {
        if (NativeMethods.GetCursorPos(out NativeMethods.POINT point))
        {
            _lastCursor = new Point(point.X, point.Y);
        }

        return _lastCursor;
    }

    private void ChaseItemOnClick(object? sender, EventArgs e)
    {
        _brain.SetMode(PetMode.Chase);
        SyncMenuChecks();
    }

    private void FreeItemOnClick(object? sender, EventArgs e)
    {
        _brain.SetMode(PetMode.FreeRoam);
        SyncMenuChecks();
    }

    private void SleepItemOnClick(object? sender, EventArgs e)
    {
        _brain.SetMode(PetMode.Sleep);
        SyncMenuChecks();
    }

    private void GroomItemOnClick(object? sender, EventArgs e)
    {
        _brain.RequestGroom();
        SyncMenuChecks();
    }

    private void ExitItemOnClick(object? sender, EventArgs e)
    {
        Close();
    }

    private void NotifyIconOnDoubleClick(object? sender, EventArgs e)
    {
        _brain.Poke();
        SyncMenuChecks();
    }

    private void SyncMenuChecks()
    {
        _chaseItem.Checked = _brain.Mode == PetMode.Chase;
        _freeItem.Checked = _brain.Mode == PetMode.FreeRoam;
        _sleepItem.Checked = _brain.Mode == PetMode.Sleep;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        // Not done in OnFormClosing: that also runs for a Windows shutdown that
        // is later cancelled, which would leave a frozen pet with no tray icon.
        _timer.Stop();
        _notifyIcon.Visible = false;
        base.OnFormClosed(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
            _notifyIcon.Dispose();
            _menu.Dispose();
            _sprites.Dispose();
            _appIcon.Dispose();
        }

        base.Dispose(disposing);
    }
}
