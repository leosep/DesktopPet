using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace DesktopPet;

/// <summary>
/// Builds every animation in memory at startup. No spritesheet is required;
/// an external spritesheet.png is intentionally not needed for the app to run.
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

    public static Icon CreateTrayIcon()
    {
        PixelCanvas canvas = new PixelCanvas(32, 32);
        CatRenderer.DrawTrayIcon(canvas);

        using Bitmap bitmap = canvas.ToBitmap();
        IntPtr handle = bitmap.GetHicon();

        try
        {
            using Icon temporary = Icon.FromHandle(handle);
            return (Icon)temporary.Clone();
        }
        finally
        {
            NativeMethods.DestroyIcon(handle);
        }
    }

    /// <summary>
    /// Development helper: writes all generated animations to a contact sheet.
    /// Run with: DesktopPet.exe --export-sprites sheet.png
    /// </summary>
    public static void ExportContactSheet(string path)
    {
        using SpriteCatalog catalog = new SpriteCatalog();
        AnimationClip[] clips =
        {
            catalog.Idle,
            catalog.Walk,
            catalog.RunChase,
            catalog.Pounce,
            catalog.Sleep,
            catalog.Groom,
            catalog.Scratch,
            catalog.Spooked,
            catalog.Meow
        };

        const int scale = 3;
        const int cell = SourceSize * scale + 8;
        const int columns = 8;

        int width = columns * cell + 8;
        int height = clips.Length * cell + 8;

        using Bitmap sheet = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using Graphics graphics = Graphics.FromImage(sheet);
        graphics.Clear(Color.FromArgb(255, 38, 38, 44));
        graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
        graphics.PixelOffsetMode = PixelOffsetMode.Half;
        graphics.SmoothingMode = SmoothingMode.None;
        graphics.CompositingQuality = CompositingQuality.HighSpeed;

        for (int row = 0; row < clips.Length; row++)
        {
            Bitmap[] frames = clips[row].Right;
            for (int column = 0; column < frames.Length; column++)
            {
                int x = 8 + column * cell;
                int y = 8 + row * cell;
                graphics.DrawImage(
                    frames[column],
                    new Rectangle(x, y, SourceSize * scale, SourceSize * scale),
                    0,
                    0,
                    SourceSize,
                    SourceSize,
                    GraphicsUnit.Pixel);
            }
        }

        string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        sheet.Save(path, ImageFormat.Png);
    }

    private static AnimationClip CreateClip(double frameSeconds, int frameCount, Action<PixelCanvas, int> drawFrame)
    {
        Bitmap[] right = new Bitmap[frameCount];
        Bitmap[] left = new Bitmap[frameCount];

        try
        {
            for (int frame = 0; frame < frameCount; frame++)
            {
                PixelCanvas canvas = new PixelCanvas(SourceSize, SourceSize);
                drawFrame(canvas, frame);
                right[frame] = canvas.ToBitmap();
                left[frame] = (Bitmap)right[frame].Clone();
                left[frame].RotateFlip(RotateFlipType.RotateNoneFlipX);
            }

            return new AnimationClip(frameSeconds, right, left);
        }
        catch
        {
            foreach (Bitmap? bitmap in right)
            {
                bitmap?.Dispose();
            }

            foreach (Bitmap? bitmap in left)
            {
                bitmap?.Dispose();
            }

            throw;
        }
    }
}
