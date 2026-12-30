using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Threading;
using MeoCursor.Services;

namespace MeoCursor;

internal sealed class CatOverlay : Window
{
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly DispatcherTimer idleTimer = new();
    private TimeSpan? lastRender;
    private CatFrames? frames;
    private RainbowCatVisual? rainbow;
    private string cat;
    private IntPtr handle;
    private CatMotion motion = null!;
    private int lastLeft = int.MinValue;
    private int lastTop = int.MinValue;
    private double nextCheck;
    private double scale;
    private Vector yarnCenter;

    public CatOverlay(string selected)
    {
        cat = selected;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.Linear);
        AllowsTransparency = true;
        WindowStyle = WindowStyle.None;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        ApplyVisual(cat);
        idleTimer.Tick += Tick;
        Closed += (_, _) =>
        {
            idleTimer.Stop();
            CompositionTarget.Rendering -= Tick;
        };
    }

    private void ApplyVisual(string selected)
    {
        if (selected == "rainbow")
        {
            frames = null;
            rainbow = new RainbowCatVisual();
            Background = Brushes.Transparent;
            Content = rainbow;
            Width = Height = RainbowCatVisual.CanvasSize;
            idleTimer.Interval = TimeSpan.FromMilliseconds(32);
        }
        else
        {
            rainbow = null;
            Content = null;
            frames = new CatFrames(selected);
            Background = frames.Image;
            Width = Height = 88;
            idleTimer.Interval = TimeSpan.FromMilliseconds(45);
        }
        lastLeft = lastTop = int.MinValue;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        handle = new WindowInteropHelper(this).Handle;
        // Keep the layered window click-through, even over the cat's opaque pixels.
        const int extendedStyle = -20;
        const int transparent = 0x20;
        const int noActivate = 0x08000000;
        SetWindowLong(handle, extendedStyle, GetWindowLong(handle, extendedStyle) | transparent | noActivate);
        scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        // YarnCursor's hotspot is (3, 3) and the ball is centered at (26, 26).
        const double offset = 23d / 48;
        yarnCenter = new Vector(GetSystemMetrics(13), GetSystemMetrics(14)) * (offset / scale);
        motion = new CatMotion(Pointer());
        CompositionTarget.Rendering += Tick;
        Tick(this, EventArgs.Empty);
    }

    private void Tick(object? sender, EventArgs e)
    {
        if (e is RenderingEventArgs render)
        {
            if (lastRender == render.RenderingTime) return;
            lastRender = render.RenderingTime;
        }
        double now = clock.Elapsed.TotalSeconds;
        if (now >= nextCheck)
        {
            nextCheck = now + .4;
            string? selected = CursorService.Selected;
            if (selected == null)
            {
                Close();
                return;
            }
            if (selected != cat)
            {
                cat = selected;
                ApplyVisual(cat);
            }
        }

        motion.Update(Pointer(), now);
        // A stationary cat doesn't need to wake the compositor at monitor refresh rate.
        bool idle = motion.Pose != CatPose.Run && motion.Speed < 2;
        if (idle != idleTimer.IsEnabled)
        {
            if (idle) CompositionTarget.Rendering -= Tick;
            else CompositionTarget.Rendering += Tick;
            idleTimer.IsEnabled = idle;
        }
        if (rainbow != null)
            rainbow.Update(motion.Position, motion.Angle, motion.Cycle, motion.Pose, motion.Speed, now);
        else
            frames?.Show(motion.Angle, motion.Cycle, motion.Pose, motion.Recline);

        Point position = motion.Position;
        int half = (int)(Width * scale / 2);
        int left = (int)Math.Round(position.X * scale) - half;
        int top = (int)Math.Round(position.Y * scale) - half;
        if (left == lastLeft && top == lastTop)
            return;
        lastLeft = left;
        lastTop = top;
        SetWindowPos(handle, IntPtr.Zero, left, top, 0, 0,
            0x0001 | 0x0004 | 0x0010);
    }

    private Point Pointer()
    {
        GetCursorPos(out var point);
        return new Point(point.X / scale, point.Y / scale) + yarnCenter;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ScreenPoint { public int X, Y; }

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out ScreenPoint point);
    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr window, int index, int value);
    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
}
