using System;
using Avalonia.Media.Imaging;

namespace DesktopPet.Avalonia;

internal sealed class AnimationClip : IDisposable
{
    public AnimationClip(double frameSeconds, WriteableBitmap[] right, WriteableBitmap[] left)
    {
        FrameSeconds = frameSeconds;
        Right = right;
        Left = left;
    }

    public double FrameSeconds { get; }

    public WriteableBitmap[] Right { get; }

    public WriteableBitmap[] Left { get; }

    public int FrameCount => Right.Length;

    public WriteableBitmap GetFrame(int index, bool flipped)
    {
        int count = FrameCount;
        int normalized = ((index % count) + count) % count;
        return flipped ? Left[normalized] : Right[normalized];
    }

    public void Dispose()
    {
        foreach (WriteableBitmap bitmap in Right)
        {
            bitmap.Dispose();
        }

        foreach (WriteableBitmap bitmap in Left)
        {
            bitmap.Dispose();
        }
    }
}
