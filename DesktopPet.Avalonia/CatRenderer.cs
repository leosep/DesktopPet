using System;
using Avalonia;
using Avalonia.Media;

namespace DesktopPet.Avalonia;

/// <summary>
/// Procedural pixel-art cat painter. Every frame is composed from hard-edged
/// primitives on a 48x48 canvas, then a one-pixel silhouette outline is added.
/// This keeps the art crisp, editable in code, and independent of any external
/// image file.
/// </summary>
internal static class CatRenderer
{
    public const int CanvasSize = 48;

    private static readonly Color Outline = Color.FromArgb(255, 26, 20, 18);
    private static readonly Color FurDark = Color.FromArgb(255, 74, 45, 30);
    private static readonly Color FurShade = Color.FromArgb(255, 55, 33, 23);
    private static readonly Color FurLight = Color.FromArgb(255, 132, 82, 52);
    private static readonly Color FurBlack = Color.FromArgb(255, 42, 36, 32);
    private static readonly Color FurBlackLight = Color.FromArgb(255, 62, 54, 48);
    private static readonly Color White = Color.FromArgb(255, 255, 255, 255);
    private static readonly Color WhiteShade = Color.FromArgb(255, 226, 222, 214);
    private static readonly Color EyeGreen = Color.FromArgb(255, 82, 212, 104);
    private static readonly Color EyeGlow = Color.FromArgb(255, 176, 248, 180);
    private static readonly Color EyeDark = Color.FromArgb(255, 14, 44, 22);
    private static readonly Color Nose = Color.FromArgb(255, 226, 144, 142);
    private static readonly Color InnerEar = Color.FromArgb(255, 206, 132, 124);
    private static readonly Color Tongue = Color.FromArgb(255, 226, 110, 124);
    private static readonly Color Claw = Color.FromArgb(255, 218, 214, 204);
    private static readonly Color Zzz = Color.FromArgb(255, 182, 168, 255);
    private static readonly Color Sound = Color.FromArgb(255, 255, 236, 245);

    // ------------------------------------------------------------------
    // Public poses
    // ------------------------------------------------------------------

    public static void DrawSitting(
        PixelCanvas canvas,
        int lift,
        FaceMood mood,
        bool mouthOpen,
        bool sound,
        int tailSway,
        bool earTwitch,
        bool groom,
        int groomPhase)
    {
        int shift = lift;

        DrawSittingTail(canvas, shift, tailSway);

        canvas.FillEllipse(19, 35 - shift, 8, 8, FurDark);
        canvas.FillEllipse(22, 38 - shift, 7, 5, FurShade);
        canvas.FillEllipse(25, 32 - shift, 7, 7, FurDark);
        canvas.FillEllipse(20, 30 - shift, 6, 4, FurBlack);
        canvas.FillEllipse(25, 30 - shift, 5, 3, FurBlack);
        canvas.Line(20, 26 - shift, 22, 31 - shift, FurBlack);
        canvas.Line(24, 25 - shift, 26, 30 - shift, FurBlack);

        canvas.FillEllipse(29, 32 - shift, 4, 6, White);
        canvas.Set(26, 37 - shift, White);
        canvas.Set(27, 38 - shift, White);
        canvas.Set(30, 38 - shift, White);
        canvas.Set(31, 37 - shift, White);

        DrawSittingLeg(canvas, 28, 32 - shift, 43, true);
        DrawSittingLeg(canvas, 32, 32 - shift, 43, true);

        int headX = groom ? 32 : 33;
        int headY = (groom ? 23 : 21) + shift;
        DrawHeadShape(canvas, headX, headY, earBack: false, earTwitch: earTwitch);

        if (groom)
        {
            DrawGroomPaw(canvas, groomPhase);
        }

        canvas.AddOutline(Outline);

        DrawFace(canvas, headX, headY, mood, mouthOpen, groom, groomPhase);
        DrawWhiskers(canvas, headX, headY);

        if (sound)
        {
            DrawSoundMarks(canvas, headX, headY);
        }
    }

    public static void DrawStanding(
        PixelCanvas canvas,
        int air,
        int bob,
        int swing,
        bool running,
        bool spooked,
        bool scratch,
        int legSpread,
        int tailSway,
        int scratchPhase)
    {
        int bodyShift = air + bob;
        int legBottom = 43 + air;
        int legTop = 33 + air;

        DrawStandingTail(canvas, bodyShift, running, spooked, tailSway);

        int backFarX = 15 - legSpread;
        int backNearX = 19 + legSpread;
        int frontFarX = 30 - legSpread;
        int frontNearX = 33 + legSpread;

        DrawLeg(canvas, backFarX + (swing / 2), legTop, legBottom - 1, FurShade, WhiteShade, -1, false);
        DrawLeg(canvas, frontFarX - (swing / 2), legTop, legBottom - 1, FurShade, WhiteShade, 1, false);
        DrawLeg(canvas, backNearX - swing, legTop, legBottom, FurDark, White, -1, swing > 0);
        DrawLeg(canvas, frontNearX + swing, legTop, legBottom, FurDark, White, 1, swing < 0);

        int bodyX = 24;
        int bodyY = (spooked ? 27 : 29) + bodyShift;
        int bodyRx = spooked ? 10 : 11;
        int bodyRy = spooked ? 7 : 7;

        canvas.FillEllipse(bodyX, bodyY, bodyRx, bodyRy, FurDark);
        canvas.FillEllipse(bodyX, bodyY - 2, bodyRx - 1, bodyRy - 3, FurBlack);
        canvas.FillEllipse(bodyX + 1, bodyY + 2, bodyRx - 3, bodyRy - 3, FurShade);
        canvas.Line(19, bodyY - 4, 21, bodyY + 2, FurBlack);
        canvas.Line(24, bodyY - 5, 26, bodyY + 1, FurBlack);
        canvas.Set(27, bodyY - 4, FurLight);
        canvas.Set(28, bodyY - 3, FurLight);
        canvas.Set(17, bodyY, FurBlackLight);

        if (spooked)
        {
            DrawBackSpikes(canvas, bodyY - bodyRy);
            canvas.FillEllipse(18, bodyY - 1, 5, 6, FurDark);
        }

        canvas.FillEllipse(31, 32 + bodyShift, 4, 5, White);
        canvas.Set(28, 36 + bodyShift, White);
        canvas.Set(29, 37 + bodyShift, White);
        canvas.Set(32, 37 + bodyShift, White);
        canvas.Set(33, 36 + bodyShift, White);

        int headX = scratch ? 36 : 35;
        int headY = (spooked ? 22 : 21) + bodyShift + (scratch ? 1 : 0);
        DrawHeadShape(canvas, headX, headY, earBack: spooked, earTwitch: false);

        if (scratch)
        {
            DrawScratchPaw(canvas, scratchPhase);
        }

        canvas.AddOutline(Outline);

        FaceMood mood = spooked ? FaceMood.Wide : scratch ? FaceMood.Normal : FaceMood.Normal;
        DrawFace(canvas, headX, headY, mood, mouthOpen: spooked, groom: false, groomPhase: -1);
        DrawWhiskers(canvas, headX, headY);

        if (scratch)
        {
            DrawScratchMarks(canvas, scratchPhase);
        }
    }

    public static void DrawSleeping(PixelCanvas canvas, int breath, bool showSmallZ, bool showBigZ)
    {
        int bodyX = 23;
        int bodyY = 37;
        int headX = 34;
        int headY = 37 - breath;

        canvas.FillEllipse(bodyX, bodyY, 12, 7 + breath, FurDark);
        canvas.FillEllipse(bodyX, bodyY - 3, 11, 4, FurBlack);
        canvas.FillEllipse(bodyX - 2, bodyY + 3, 8, 3, FurShade);

        canvas.FillEllipse(36, 41, 4, 2, White);
        canvas.FillRect(38, 42, 4, 2, White);
        canvas.Set(37, 43, WhiteShade);

        DrawSleepingTail(canvas, breath);

        DrawHeadShape(canvas, headX, headY, earBack: false, earTwitch: false);

        canvas.AddOutline(Outline);

        DrawFace(canvas, headX, headY, FaceMood.Asleep, mouthOpen: false, groom: false, groomPhase: -1);
        DrawWhiskers(canvas, headX, headY);

        if (showSmallZ)
        {
            DrawZ(canvas, 41, 29, 3, Zzz);
        }

        if (showBigZ)
        {
            DrawZ(canvas, 43, 23, 4, Zzz);
        }
    }

    // ------------------------------------------------------------------
    // Body parts
    // ------------------------------------------------------------------

    private static void DrawSittingTail(PixelCanvas canvas, int shift, int sway)
    {
        FluffyCircle(canvas, 14, 36 - shift, 3, FurDark);
        FluffyCircle(canvas, 10, 40 - shift, 3, FurDark);
        FluffyCircle(canvas, 8, 43 + sway, 2, FurDark);
        FluffyCircle(canvas, 11, 45 + sway, 2, FurBlack);
        FluffyCircle(canvas, 15, 45 + sway, 1, FurBlack);
        canvas.Set(6, 41 + sway, FurBlackLight);
        canvas.Set(13, 46 + sway, FurBlack);
    }

    private static void DrawStandingTail(PixelCanvas canvas, int shift, bool running, bool spooked, int sway)
    {
        if (spooked)
        {
            FluffyCircle(canvas, 13, 28 + shift, 3, FurDark);
            FluffyCircle(canvas, 10, 24 + shift, 3, FurDark);
            FluffyCircle(canvas, 8, 19 + shift, 2, FurBlack);
            FluffyCircle(canvas, 9 + sway, 13 + shift, 2, FurBlack);
            canvas.Set(7 + sway, 10 + shift, FurBlack);
            canvas.Set(11 + sway, 14 + shift, FurBlackLight);
            return;
        }

        int length = running ? 4 : 0;
        FluffyCircle(canvas, 13, 28 + shift, 3, FurDark);
        FluffyCircle(canvas, 9 - length, 26 + shift + (sway / 2), 3, FurDark);
        FluffyCircle(canvas, 6 - length, 22 + shift + sway, 2, FurBlack);
        FluffyCircle(canvas, 5 - length, 17 + shift + sway, 2, FurBlack);

        if (running)
        {
            canvas.Set(2, 20 + shift, FurBlack);
            canvas.Set(3, 16 + shift, FurBlackLight);
        }
    }

    private static void DrawSleepingTail(PixelCanvas canvas, int breath)
    {
        FluffyCircle(canvas, 12, 40, 3, FurDark);
        FluffyCircle(canvas, 8, 43, 3, FurDark);
        FluffyCircle(canvas, 10, 46, 2, FurBlack);
        FluffyCircle(canvas, 17, 46, 2, FurBlack);
        FluffyCircle(canvas, 22, 44 - (breath / 2), 2, FurBlack);
        canvas.Set(20, 46, FurBlackLight);
    }

    private static void DrawSittingLeg(PixelCanvas canvas, int x, int top, int bottom, bool forward)
    {
        canvas.FillRect(x, top, 3, bottom - top + 1, FurDark);
        canvas.FillRect(x, bottom - 3, 3, 4, White);
        canvas.Set(x, bottom, WhiteShade);
        canvas.Set(x + 2, bottom, WhiteShade);

        if (forward)
        {
            canvas.FillRect(x + 2, bottom - 2, 2, 2, White);
            canvas.Set(x + 3, bottom, WhiteShade);
        }
    }

    private static void DrawLeg(
        PixelCanvas canvas,
        int x,
        int top,
        int bottom,
        Color fur,
        Color sock,
        int pawDirection,
        bool lifted)
    {
        if (bottom < top + 2)
        {
            bottom = top + 2;
        }

        canvas.FillRect(x, top, 3, bottom - top + 1, fur);
        canvas.FillRect(x, bottom - 3, 3, 4, sock);

        if (pawDirection > 0)
        {
            canvas.FillRect(x + 2, bottom - 2, 2, 2, sock);
            canvas.Set(x + 3, bottom, WhiteShade);
        }
        else if (pawDirection < 0)
        {
            canvas.FillRect(x - 1, bottom - 2, 2, 2, sock);
            canvas.Set(x - 1, bottom, WhiteShade);
        }

        if (lifted)
        {
            canvas.Set(x, bottom, WhiteShade);
            canvas.Set(x + 2, bottom, WhiteShade);
        }
    }

    private static void DrawHeadShape(PixelCanvas canvas, int cx, int cy, bool earBack, bool earTwitch)
    {
        int earLift = earTwitch ? 1 : 0;
        int tipY = earBack ? cy - 8 : cy - 12 - earLift;
        int tipSpread = earBack ? 7 : 4;

        canvas.FillTriangle(
            new PixelPoint(cx - tipSpread, tipY),
            new PixelPoint(cx - 7, cy - 3),
            new PixelPoint(cx - 1, cy - 6),
            FurDark);
        canvas.FillTriangle(
            new PixelPoint(cx + tipSpread, tipY),
            new PixelPoint(cx + 1, cy - 6),
            new PixelPoint(cx + 6, cy - 3),
            FurDark);

        canvas.FillEllipse(cx, cy, 7, 6, FurDark);
        canvas.FillEllipse(cx, cy - 2, 6, 4, FurBlack);
        canvas.FillEllipse(cx - 6, cy + 2, 2, 3, FurDark);
        canvas.FillEllipse(cx + 6, cy + 2, 2, 2, FurDark);
        canvas.FillRect(cx - 2, cy - 5, 1, 3, FurBlack);
        canvas.FillRect(cx + 1, cy - 5, 1, 2, FurBlack);
        canvas.Set(cx + 4, cy - 4, FurBlackLight);
        canvas.Set(cx - 4, cy - 3, FurBlackLight);

        canvas.FillTriangle(
            new PixelPoint(cx - 4, tipY + 2),
            new PixelPoint(cx - 6, cy - 5),
            new PixelPoint(cx - 2, cy - 6),
            InnerEar);
        canvas.FillTriangle(
            new PixelPoint(cx + 4, tipY + 2),
            new PixelPoint(cx + 1, cy - 6),
            new PixelPoint(cx + 5, cy - 4),
            InnerEar);

        canvas.FillEllipse(cx + 4, cy + 3, 3, 2, White);
        canvas.FillRect(cx + 2, cy + 4, 3, 1, White);
        canvas.Set(cx + 2, cy + 5, White);
        canvas.Set(cx + 1, cy + 4, WhiteShade);
    }

    private static void DrawFace(
        PixelCanvas canvas,
        int cx,
        int cy,
        FaceMood mood,
        bool mouthOpen,
        bool groom,
        int groomPhase)
    {
        int farX = cx - 4;
        int nearX = cx + 2;
        int eyeY = cy - 1;

        DrawEye(canvas, farX, eyeY, mood, large: false);
        DrawEye(canvas, nearX, eyeY, mood, large: mood == FaceMood.Wide);

        int noseX = cx + 5;
        int noseY = cy + 2;
        canvas.FillRect(noseX, noseY, 2, 1, Nose);
        canvas.Set(noseX, noseY, Color.FromArgb(255, 244, 176, 172));

        int mouthY = cy + 4;
        if (mouthOpen)
        {
            canvas.FillRect(cx + 4, mouthY, 3, 2, Outline);
            canvas.FillRect(cx + 5, mouthY + 1, 1, 1, Tongue);
        }
        else if (groom && (groomPhase == 1 || groomPhase == 2))
        {
            canvas.FillRect(cx + 5, mouthY, 2, 1, Tongue);
            canvas.Set(cx + 4, mouthY - 1, Outline);
        }
        else
        {
            canvas.Set(cx + 5, mouthY, Outline);
            canvas.Set(cx + 6, mouthY, Outline);
        }

        if (mood == FaceMood.Wide)
        {
            canvas.Set(cx + 3, cy - 4, FurBlackLight);
            canvas.Set(cx + 6, cy - 4, FurBlackLight);
        }
    }

    private static void DrawEye(PixelCanvas canvas, int x, int y, FaceMood mood, bool large)
    {
        switch (mood)
        {
            case FaceMood.Blink:
                canvas.FillRect(x, y + 1, 3, 1, Outline);
                break;

            case FaceMood.Happy:
                canvas.Set(x, y + 2, Outline);
                canvas.Set(x + 1, y + 1, Outline);
                canvas.Set(x + 2, y + 2, Outline);
                break;

            case FaceMood.Asleep:
                canvas.FillRect(x, y + 2, 3, 1, Outline);
                break;

            case FaceMood.Wide:
                canvas.FillRect(x, y - 1, 3, 4, Outline);
                canvas.FillRect(x, y, 3, 3, EyeGreen);
                canvas.Set(x, y, EyeGlow);
                canvas.Set(x + 1, y + 1, EyeDark);
                canvas.Set(x + 1, y + 2, EyeDark);
                break;

            default:
                canvas.FillRect(x, y, 3, 3, EyeGreen);
                canvas.Set(x, y, EyeGlow);
                canvas.Set(x + 2, y + 1, EyeDark);
                canvas.Set(x + 2, y + 2, EyeDark);
                if (large)
                {
                    canvas.Set(x, y + 2, EyeGreen);
                }

                break;
        }
    }

    private static void DrawWhiskers(PixelCanvas canvas, int cx, int cy)
    {
        int startX = cx + 8;
        int startY = cy + 2;

        canvas.Line(startX, startY, startX + 6, startY - 2, White);
        canvas.Line(startX, startY + 1, startX + 7, startY + 1, White);
        canvas.Line(startX, startY + 2, startX + 6, startY + 4, White);
        canvas.Set(startX + 6, startY - 2, WhiteShade);
        canvas.Set(startX + 7, startY + 1, WhiteShade);
    }

    private static void DrawGroomPaw(PixelCanvas canvas, int phase)
    {
        int lift = phase == 1 ? -1 : 0;
        int x = 33;
        int y = 27 + lift;

        canvas.FillRect(x, y, 5, 6, Outline);
        canvas.FillRect(x, y + 1, 4, 4, White);
        canvas.FillRect(x, y + 4, 4, 1, WhiteShade);
        canvas.Set(x + 1, y + 2, White);
        canvas.Set(x + 2, y + 2, White);
        canvas.Set(x + 1, y + 4, FurShade);
        canvas.Set(x + 2, y + 4, FurShade);
    }

    private static void DrawScratchPaw(PixelCanvas canvas, int phase)
    {
        int lift = phase == 1 ? 1 : 0;
        int y = 27 + lift;

        canvas.FillRect(34, y, 5, 6, Outline);
        canvas.FillRect(34, y + 1, 4, 4, White);
        canvas.FillRect(34, y + 4, 4, 1, WhiteShade);
        canvas.Set(35, y + 4, FurShade);
        canvas.Set(36, y + 4, FurShade);
    }

    private static void DrawScratchMarks(PixelCanvas canvas, int phase)
    {
        if (phase == 1)
        {
            return;
        }

        int shift = phase == 1 ? 1 : 0;
        canvas.Line(42, 29 + shift, 43, 34 + shift, Claw);
        canvas.Line(44, 27 + shift, 45, 33 + shift, Claw);
        canvas.Line(46, 30 + shift, 46, 35 + shift, Claw);
        canvas.Set(42, 29 + shift, White);
        canvas.Set(44, 27 + shift, White);
    }

    private static void DrawBackSpikes(PixelCanvas canvas, int topY)
    {
        for (int x = 15; x <= 31; x += 3)
        {
            canvas.FillTriangle(
                new PixelPoint(x, topY + 1),
                new PixelPoint(x + 1, topY - 3),
                new PixelPoint(x + 3, topY + 1),
                FurBlack);
        }

        canvas.Set(14, topY, FurBlack);
        canvas.Set(32, topY, FurBlack);
    }

    private static void DrawSoundMarks(PixelCanvas canvas, int cx, int cy)
    {
        int x = cx + 11;
        int y = cy - 7;
        canvas.Line(x, y + 2, x + 2, y, Sound);
        canvas.Line(x, y + 4, x + 3, y + 4, Sound);
        canvas.Line(x, y + 6, x + 2, y + 8, Sound);
        canvas.Set(x + 3, y, White);
        canvas.Set(x + 4, y + 4, White);
    }

    private static void DrawZ(PixelCanvas canvas, int x, int y, int size, Color color)
    {
        for (int i = 0; i < size; i++)
        {
            canvas.Set(x + i, y, color);
            canvas.Set(x + size - 1 - i, y + i, color);
            canvas.Set(x + i, y + size - 1, color);
        }
    }

    public static void DrawTrayIcon(PixelCanvas canvas)
    {
        canvas.FillTriangle(new PixelPoint(9, 3), new PixelPoint(5, 14), new PixelPoint(15, 10), FurDark);
        canvas.FillTriangle(new PixelPoint(23, 3), new PixelPoint(17, 10), new PixelPoint(27, 14), FurDark);
        canvas.FillEllipse(16, 18, 11, 9, FurDark);
        canvas.FillEllipse(16, 14, 10, 5, FurBlack);
        canvas.FillEllipse(5, 21, 3, 4, FurDark);
        canvas.FillEllipse(27, 21, 3, 4, FurDark);

        canvas.FillTriangle(new PixelPoint(9, 6), new PixelPoint(7, 13), new PixelPoint(13, 10), InnerEar);
        canvas.FillTriangle(new PixelPoint(23, 6), new PixelPoint(19, 10), new PixelPoint(25, 13), InnerEar);

        canvas.FillEllipse(19, 23, 6, 4, White);
        canvas.FillRect(15, 25, 7, 1, White);
        canvas.FillRect(5, 15, 1, 4, FurBlack);
        canvas.FillRect(26, 15, 1, 4, FurBlack);

        canvas.AddOutline(Outline);

        DrawEye(canvas, 9, 17, FaceMood.Normal, large: true);
        DrawEye(canvas, 20, 17, FaceMood.Normal, large: true);

        canvas.FillRect(20, 22, 3, 2, Nose);
        canvas.Set(20, 22, Color.FromArgb(255, 244, 176, 172));
        canvas.FillRect(20, 25, 3, 1, Outline);
        canvas.Set(19, 26, Outline);
        canvas.Set(22, 26, Outline);

        canvas.Line(26, 23, 31, 21, White);
        canvas.Line(26, 24, 31, 24, White);
        canvas.Line(26, 25, 30, 28, White);
        canvas.Line(6, 23, 1, 21, White);
        canvas.Line(6, 24, 0, 24, White);
        canvas.Line(6, 25, 1, 28, White);
    }

    private static void FluffyCircle(PixelCanvas canvas, int x, int y, int radius, Color color)
    {
        canvas.FillEllipse(x, y, radius, radius, color);
        canvas.Set(x - radius - 1, y, color);
        canvas.Set(x + radius + 1, y + 1, color);
        canvas.Set(x, y - radius - 1, color);
        canvas.Set(x + 1, y + radius + 1, color);
    }
}
