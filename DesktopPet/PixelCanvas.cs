using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace DesktopPet;

/// <summary>
/// A tiny software rasterizer that works in 32-bit ARGB space. Everything is
/// drawn with hard pixel edges (no anti-aliasing) so the result stays pixel art
/// at any integer scale.
/// </summary>
internal sealed class PixelCanvas
{
    private readonly int _width;
    private readonly int _height;
    private readonly uint[] _pixels;

    public PixelCanvas(int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        _width = width;
        _height = height;
        _pixels = new uint[width * height];
    }

    public int Width => _width;

    public int Height => _height;

    public static uint Pack(Color color)
    {
        return ((uint)color.A << 24) | ((uint)color.R << 16) | ((uint)color.G << 8) | color.B;
    }

    public void Set(int x, int y, Color color)
    {
        if ((uint)x >= (uint)_width || (uint)y >= (uint)_height)
        {
            return;
        }

        _pixels[(y * _width) + x] = Pack(color);
    }

    public bool IsOpaque(int x, int y)
    {
        if ((uint)x >= (uint)_width || (uint)y >= (uint)_height)
        {
            return false;
        }

        return (_pixels[(y * _width) + x] >> 24) != 0;
    }

    public void FillRect(int x, int y, int width, int height, Color color)
    {
        int x0 = Math.Max(0, x);
        int y0 = Math.Max(0, y);
        int x1 = Math.Min(_width, x + width);
        int y1 = Math.Min(_height, y + height);
        uint packed = Pack(color);

        for (int py = y0; py < y1; py++)
        {
            int row = py * _width;
            for (int px = x0; px < x1; px++)
            {
                _pixels[row + px] = packed;
            }
        }
    }

    public void FillEllipse(int centerX, int centerY, int radiusX, int radiusY, Color color)
    {
        if (radiusX <= 0 || radiusY <= 0)
        {
            return;
        }

        int y0 = Math.Max(0, centerY - radiusY);
        int y1 = Math.Min(_height - 1, centerY + radiusY);
        uint packed = Pack(color);

        for (int y = y0; y <= y1; y++)
        {
            double dy = (y - centerY) / (double)radiusY;
            double remainder = 1.0 - (dy * dy);
            if (remainder < 0.0)
            {
                continue;
            }

            int halfWidth = (int)Math.Floor(radiusX * Math.Sqrt(remainder));
            int x0 = Math.Max(0, centerX - halfWidth);
            int x1 = Math.Min(_width - 1, centerX + halfWidth);
            int row = y * _width;

            for (int x = x0; x <= x1; x++)
            {
                _pixels[row + x] = packed;
            }
        }
    }

    public void Line(int x0, int y0, int x1, int y1, Color color)
    {
        int dx = Math.Abs(x1 - x0);
        int sx = x0 < x1 ? 1 : -1;
        int dy = -Math.Abs(y1 - y0);
        int sy = y0 < y1 ? 1 : -1;
        int error = dx + dy;

        while (true)
        {
            Set(x0, y0, color);

            if (x0 == x1 && y0 == y1)
            {
                break;
            }

            int doubled = error * 2;
            if (doubled >= dy)
            {
                error += dy;
                x0 += sx;
            }

            if (doubled <= dx)
            {
                error += dx;
                y0 += sy;
            }
        }
    }

    public void FillTriangle(Point p0, Point p1, Point p2, Color color)
    {
        Point[] points = { p0, p1, p2 };
        Array.Sort(points, static (a, b) => a.Y == b.Y ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));

        Point top = points[0];
        Point middle = points[1];
        Point bottom = points[2];

        if (bottom.Y == top.Y)
        {
            return;
        }

        uint packed = Pack(color);

        for (int y = top.Y; y <= bottom.Y; y++)
        {
            int xa = InterpolateX(top, bottom, y);
            int xb = y <= middle.Y
                ? InterpolateX(top, middle, y)
                : InterpolateX(middle, bottom, y);

            if (xa > xb)
            {
                (xa, xb) = (xb, xa);
            }

            xa = Math.Max(0, xa);
            xb = Math.Min(_width - 1, xb);

            int row = y * _width;
            for (int x = xa; x <= xb; x++)
            {
                _pixels[row + x] = packed;
            }
        }
    }

    private static int InterpolateX(Point a, Point b, int y)
    {
        if (a.Y == b.Y)
        {
            return a.X;
        }

        return a.X + (int)Math.Round((b.X - a.X) * (y - a.Y) / (double)(b.Y - a.Y));
    }

    /// <summary>
    /// Adds a crisp one-pixel dark contour around every opaque shape. The
    /// contour is computed from the silhouette, so thin limbs and ears keep a
    /// clean outline without anti-aliasing.
    /// </summary>
    public void AddOutline(Color color)
    {
        uint[] source = (uint[])_pixels.Clone();
        uint packed = Pack(color);

        for (int y = 0; y < _height; y++)
        {
            for (int x = 0; x < _width; x++)
            {
                int index = (y * _width) + x;
                if ((source[index] >> 24) != 0)
                {
                    continue;
                }

                bool touching =
                    (x > 0 && (source[index - 1] >> 24) != 0) ||
                    (x < _width - 1 && (source[index + 1] >> 24) != 0) ||
                    (y > 0 && (source[index - _width] >> 24) != 0) ||
                    (y < _height - 1 && (source[index + _width] >> 24) != 0);

                if (touching)
                {
                    _pixels[index] = packed;
                }
            }
        }
    }

    public Bitmap ToBitmap()
    {
        Bitmap bitmap = new Bitmap(_width, _height, PixelFormat.Format32bppArgb);
        BitmapData data = bitmap.LockBits(
            new Rectangle(0, 0, _width, _height),
            ImageLockMode.WriteOnly,
            PixelFormat.Format32bppArgb);

        try
        {
            int[] row = new int[_width];

            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    row[x] = unchecked((int)_pixels[(y * _width) + x]);
                }

                Marshal.Copy(row, 0, IntPtr.Add(data.Scan0, y * data.Stride), _width);
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        return bitmap;
    }

    /// <summary>
    /// Writes a bitmap to a PNG, used only by the optional sprite-sheet export
    /// (handy for tweaking the generated art).
    /// </summary>
    public void SavePng(string path)
    {
        using Bitmap bitmap = ToBitmap();
        bitmap.Save(path, ImageFormat.Png);
    }
}
