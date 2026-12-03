using System;
using Avalonia.Media.Imaging;

namespace DesktopPet.Avalonia;

/// <summary>
/// Builds every animation in memory at startup. No spritesheet is required;
/// an external image is intentionally not needed for the app to run.
/// </summary>
internal static class SpriteFactory
{
    public const int SourceSize = CatRenderer.CanvasSize;

    public static AnimationClip CreateIdle()
    {
        return CreateClip(0.18, 8, static (canvas, frame) =>
        {
            bool blink = frame == 5 || frame == 6;
            int lift = frame == 2 || frame == 3 ? 1 : 0;
            int sway = (int)Math.Round(Math.Sin(frame * Math.PI / 4.0) * 1.5);
            CatRenderer.DrawSitting(
                canvas,
                lift,
                blink ? FaceMood.Blink : FaceMood.Normal,
                mouthOpen: false,
                sound: false,
                tailSway: sway,
                earTwitch: frame == 3,
                groom: false,
                groomPhase: -1);
        });
    }

    public static AnimationClip CreateWalk()
    {
        return CreateClip(0.10, 6, static (canvas, frame) =>
        {
            double phase = frame * Math.PI / 3.0;
            int swing = (int)Math.Round(Math.Sin(phase) * 3.0);
            int bob = frame % 2 == 0 ? 0 : 1;
            CatRenderer.DrawStanding(
                canvas,
                air: 0,
                bob: bob,
                swing: swing,
                running: false,
                spooked: false,
                scratch: false,
                legSpread: 0,
                tailSway: frame % 2 == 0 ? 0 : 1,
                scratchPhase: 0);
        });
    }

    public static AnimationClip CreateRunChase()
    {
        return CreateClip(0.075, 6, static (canvas, frame) =>
        {
            double phase = frame * Math.PI / 3.0;
            int swing = (int)Math.Round(Math.Sin(phase) * 4.0);
            int bob = frame % 2 == 0 ? 0 : 1;
            CatRenderer.DrawStanding(
                canvas,
                air: 0,
                bob: bob,
                swing: swing,
                running: true,
                spooked: false,
                scratch: false,
                legSpread: 1,
                tailSway: frame % 2 == 0 ? 0 : 1,
                scratchPhase: 0);
        });
    }

    public static AnimationClip CreatePounce()
    {
        int[] air = { 2, 0, -4, -7, -4, 0 };
        int[] swing = { 0, 4, 6, 5, 2, -2 };
        int[] spread = { -1, 1, 3, 4, 2, 0 };

        return CreateClip(0.085, 6, (canvas, frame) =>
        {
            CatRenderer.DrawStanding(
                canvas,
                air: air[frame],
                bob: 0,
                swing: swing[frame],
                running: true,
                spooked: false,
                scratch: false,
                legSpread: spread[frame],
                tailSway: frame < 3 ? 1 : 0,
                scratchPhase: 0);
        });
    }

    public static AnimationClip CreateSleep()
    {
        return CreateClip(0.45, 6, static (canvas, frame) =>
        {
            int breath = frame == 2 || frame == 3 ? 1 : 0;
            CatRenderer.DrawSleeping(canvas, breath, frame >= 1, frame >= 3);
        });
    }

    public static AnimationClip CreateGroom()
    {
        return CreateClip(0.16, 8, static (canvas, frame) =>
        {
            int phase = frame % 4;
            int lift = phase == 3 ? 1 : 0;
            int sway = (int)Math.Round(Math.Sin(frame * Math.PI / 4.0));
            CatRenderer.DrawSitting(
                canvas,
                lift,
                phase == 1 ? FaceMood.Happy : FaceMood.Normal,
                mouthOpen: false,
                sound: false,
                tailSway: sway,
                earTwitch: false,
                groom: true,
                groomPhase: phase);
        });
    }

    public static AnimationClip CreateScratch()
    {
        return CreateClip(0.115, 6, static (canvas, frame) =>
        {
            int phase = frame % 3;
            CatRenderer.DrawStanding(
                canvas,
                air: 0,
                bob: phase == 1 ? 1 : 0,
                swing: 0,
                running: false,
                spooked: false,
                scratch: true,
                legSpread: 0,
                tailSway: frame % 2,
                scratchPhase: phase);
        });
    }

    public static AnimationClip CreateSpooked()
    {
        return CreateClip(0.13, 6, static (canvas, frame) =>
        {
            CatRenderer.DrawStanding(
                canvas,
                air: 0,
                bob: frame % 2,
                swing: 0,
                running: false,
                spooked: true,
                scratch: false,
                legSpread: 1,
                tailSway: frame % 2,
                scratchPhase: 0);
        });
    }

    public static AnimationClip CreateMeow()
    {
        return CreateClip(0.14, 8, static (canvas, frame) =>
        {
            int phase = frame % 4;
            bool open = phase == 1 || phase == 2;
            int lift = phase == 2 ? 1 : 0;
            int sway = (int)Math.Round(Math.Sin(frame * Math.PI / 4.0) * 1.5);
            CatRenderer.DrawSitting(
                canvas,
                lift,
                open ? FaceMood.Wide : FaceMood.Normal,
                mouthOpen: open,
                sound: open,
                tailSway: sway,
                earTwitch: false,
                groom: false,
                groomPhase: -1);
        });
    }

    /// <summary>
    /// Builds a small PNG used for the tray icon and the window icon.
    /// </summary>
    public static byte[] CreateTrayIconPng()
    {
        PixelCanvas canvas = new(32, 32);
        CatRenderer.DrawTrayIcon(canvas);
        return canvas.ToPngBytes();
    }

    private static AnimationClip CreateClip(double frameSeconds, int frameCount, Action<PixelCanvas, int> drawFrame)
    {
        var right = new WriteableBitmap[frameCount];
        var left = new WriteableBitmap[frameCount];

        try
        {
            for (int frame = 0; frame < frameCount; frame++)
            {
                PixelCanvas canvas = new(SourceSize, SourceSize);
                drawFrame(canvas, frame);
                right[frame] = canvas.ToBitmap(flipX: false);
                left[frame] = canvas.ToBitmap(flipX: true);
            }

            return new AnimationClip(frameSeconds, right, left);
        }
        catch
        {
            foreach (var bitmap in right)
            {
                bitmap?.Dispose();
            }

            foreach (var bitmap in left)
            {
                bitmap?.Dispose();
            }

            throw;
        }
    }
}
