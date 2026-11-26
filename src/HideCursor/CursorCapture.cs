using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace HideCursor
{
    internal sealed class CapturedCursor : IDisposable
    {
        public Bitmap Image { get; private set; }
        public Point Hotspot { get; private set; }

        public CapturedCursor(Bitmap image, Point hotspot)
        {
            Image = image;
            Hotspot = hotspot;
        }

        public void Dispose()
        {
            if (Image != null)
            {
                Image.Dispose();
                Image = null;
            }
        }
    }

    internal static class CursorCapture
    {
        public static CapturedCursor TryCaptureCurrent()
        {
            IntPtr copied = IntPtr.Zero;
            try
            {
                var info = new NativeMethods.CURSORINFO();
                info.CbSize = Marshal.SizeOf(typeof(NativeMethods.CURSORINFO));
                if (!NativeMethods.GetCursorInfo(ref info) || info.HCursor == IntPtr.Zero)
                    return null;

                copied = NativeMethods.CopyIcon(info.HCursor);
                if (copied == IntPtr.Zero)
                    return null;

                NativeMethods.ICONINFO iconInfo;
                if (!NativeMethods.GetIconInfo(copied, out iconInfo))
                    return null;

                try
                {
                    var hotspot = new Point(iconInfo.XHotspot, iconInfo.YHotspot);
                    var width = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXCURSOR);
                    var height = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYCURSOR);
                    if (width <= 0) width = 32;
                    if (height <= 0) height = 32;

                    var bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb);
                    using (var g = Graphics.FromImage(bmp))
                    {
                        g.Clear(Color.Transparent);
                        var hdc = g.GetHdc();
                        try
                        {
                            NativeMethods.DrawIconEx(
                                hdc,
                                0,
                                0,
                                copied,
                                width,
                                height,
                                0,
                                IntPtr.Zero,
                                NativeMethods.DI_NORMAL);
                        }
                        finally
                        {
                            g.ReleaseHdc(hdc);
                        }
                    }

                    // If DrawIconEx left an empty bitmap, fall back to Icon.ToBitmap
                    if (IsMostlyTransparent(bmp))
                    {
                        bmp.Dispose();
                        using (var icon = Icon.FromHandle(copied))
                        {
                            // Icon.FromHandle does not take ownership; Copy creates a Bitmap copy
                            var fromIcon = icon.ToBitmap();
                            bmp = new Bitmap(fromIcon.Width, fromIcon.Height, PixelFormat.Format32bppArgb);
                            using (var g = Graphics.FromImage(bmp))
                            {
                                g.Clear(Color.Transparent);
                                g.DrawImageUnscaled(fromIcon, 0, 0);
                            }
                            fromIcon.Dispose();
                        }
                    }

                    return new CapturedCursor(bmp, hotspot);
                }
                finally
                {
                    if (iconInfo.HbmColor != IntPtr.Zero)
                        NativeMethods.DeleteObject(iconInfo.HbmColor);
                    if (iconInfo.HbmMask != IntPtr.Zero)
                        NativeMethods.DeleteObject(iconInfo.HbmMask);
                }
            }
            catch
            {
                return null;
            }
            finally
            {
                if (copied != IntPtr.Zero)
                    NativeMethods.DestroyIcon(copied);
            }
        }

        public static CapturedCursor CreateFallbackArrow()
        {
            var bmp = new Bitmap(24, 24, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                var points = new Point[]
                {
                    new Point(1, 1),
                    new Point(1, 17),
                    new Point(5, 13),
                    new Point(9, 21),
                    new Point(12, 20),
                    new Point(8, 12),
                    new Point(14, 12)
                };
                g.FillPolygon(Brushes.White, points);
                g.DrawPolygon(Pens.Black, points);
            }

            return new CapturedCursor(bmp, new Point(0, 0));
        }

        private static bool IsMostlyTransparent(Bitmap bmp)
        {
            var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
            var data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                var bytes = Math.Abs(data.Stride) * bmp.Height;
                var buffer = new byte[bytes];
                Marshal.Copy(data.Scan0, buffer, 0, bytes);
                var opaque = 0;
                for (var i = 3; i < buffer.Length; i += 4)
                {
                    if (buffer[i] > 16)
                        opaque++;
                }
                return opaque < 8;
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }
    }
}
