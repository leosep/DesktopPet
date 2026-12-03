using System;
using System.Drawing;

namespace DesktopPet;

internal sealed class AnimationClip : IDisposable
{
    public AnimationClip(double frameSeconds, Bitmap[] right, Bitmap[] left)
    {
        FrameSeconds = frameSeconds;
        Right = right;
        Left = left;
    }

    public double FrameSeconds { get; }

    public Bitmap[] Right { get; }

    public Bitmap[] Left { get; }

    public int FrameCount => Right.Length;

    public Bitmap GetFrame(int index, bool flipped)
    {
        int count = FrameCount;
        int normalized = ((index % count) + count) % count;
        return flipped ? Left[normalized] : Right[normalized];
    }

    public void Dispose()
    {
        foreach (Bitmap bitmap in Right)
        {
            bitmap.Dispose();
        }

        foreach (Bitmap bitmap in Left)
        {
            bitmap.Dispose();
        }
    }
}
