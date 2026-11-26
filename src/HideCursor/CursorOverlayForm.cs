using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HideCursor
{
    /// <summary>
    /// Click-through topmost overlay that paints a captured cursor with per-pixel alpha.
    /// </summary>
    internal sealed class CursorOverlayForm : Form
    {
        public CursorOverlayForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(32, 32);
            BackColor = Color.Black;
            Enabled = false;
            Visible = false;
        }

        public void ShowAt(Point screenPoint, CapturedCursor cursor, Rectangle displayBounds)
        {
            var image = cursor.Image;
            var hotspot = new Point(
                Math.Max(0, Math.Min(cursor.Hotspot.X, image.Width - 1)),
                Math.Max(0, Math.Min(cursor.Hotspot.Y, image.Height - 1)));

            // Mirror at an edge when it keeps more of the cursor visible at the same hotspot.
            if (ShouldMirror(screenPoint.X, hotspot.X, image.Width, displayBounds.Left, displayBounds.Right))
            {
                image.RotateFlip(RotateFlipType.RotateNoneFlipX);
                hotspot.X = image.Width - 1 - hotspot.X;
            }
            if (ShouldMirror(screenPoint.Y, hotspot.Y, image.Height, displayBounds.Top, displayBounds.Bottom))
            {
                image.RotateFlip(RotateFlipType.RotateNoneFlipY);
                hotspot.Y = image.Height - 1 - hotspot.Y;
            }

            var imageLocation = new Point(screenPoint.X - hotspot.X, screenPoint.Y - hotspot.Y);
            var visibleBounds = Rectangle.Intersect(new Rectangle(imageLocation, image.Size), displayBounds);
            var sourceOffset = new Point(visibleBounds.X - imageLocation.X, visibleBounds.Y - imageLocation.Y);
            Bounds = visibleBounds;
            UpdateLayeredContent(image, visibleBounds, sourceOffset);
            if (!Visible)
                Show();

            NativeMethods.SetWindowPos(
                Handle,
                new IntPtr(NativeMethods.HWND_TOPMOST),
                0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
        }

        private static bool ShouldMirror(int point, int hotspot, int size, int min, int max)
        {
            var before = point - min;
            var after = max - 1 - point;
            var tail = size - 1 - hotspot;
            return Math.Min(before, tail) + Math.Min(after, hotspot)
                 > Math.Min(before, hotspot) + Math.Min(after, tail);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_LAYERED
                              | NativeMethods.WS_EX_TRANSPARENT
                              | NativeMethods.WS_EX_TOOLWINDOW
                              | NativeMethods.WS_EX_NOACTIVATE
                              | NativeMethods.WS_EX_TOPMOST;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            var style = NativeMethods.GetWindowLong(Handle, NativeMethods.GWL_EXSTYLE);
            NativeMethods.SetWindowLong(
                Handle,
                NativeMethods.GWL_EXSTYLE,
                style
                | NativeMethods.WS_EX_LAYERED
                | NativeMethods.WS_EX_TRANSPARENT
                | NativeMethods.WS_EX_TOOLWINDOW
                | NativeMethods.WS_EX_NOACTIVATE
                | NativeMethods.WS_EX_TOPMOST);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // Content is drawn via UpdateLayeredWindow
        }

        private void UpdateLayeredContent(Bitmap image, Rectangle visibleBounds, Point sourceOffset)
        {
            var width = image.Width;
            var height = image.Height;

            var screenDc = NativeMethods.GetDC(IntPtr.Zero);
            var memDc = NativeMethods.CreateCompatibleDC(screenDc);
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;
            IntPtr bits = IntPtr.Zero;

            try
            {
                var bmi = new NativeMethods.BITMAPINFO();
                bmi.BmiHeader.BiSize = Marshal.SizeOf(typeof(NativeMethods.BITMAPINFOHEADER));
                bmi.BmiHeader.BiWidth = width;
                bmi.BmiHeader.BiHeight = -height; // top-down
                bmi.BmiHeader.BiPlanes = 1;
                bmi.BmiHeader.BiBitCount = 32;
                bmi.BmiHeader.BiCompression = (int)NativeMethods.BI_RGB;

                hBitmap = NativeMethods.CreateDIBSection(screenDc, ref bmi, NativeMethods.DIB_RGB_COLORS, out bits, IntPtr.Zero, 0);
                if (hBitmap == IntPtr.Zero || bits == IntPtr.Zero)
                    return;

                oldBitmap = NativeMethods.SelectObject(memDc, hBitmap);

                var rect = new Rectangle(0, 0, width, height);
                var data = image.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                try
                {
                    var stride = Math.Abs(data.Stride);
                    var buffer = new byte[stride * height];
                    Marshal.Copy(data.Scan0, buffer, 0, buffer.Length);

                    // Copy premultiplied-friendly ARGB into DIB (Windows expects premultiplied for ULW_ALPHA)
                    PremultiplyAndCopy(buffer, stride, width, height, bits);
                }
                finally
                {
                    image.UnlockBits(data);
                }

                var dst = new NativeMethods.POINT(visibleBounds.X, visibleBounds.Y);
                var src = new NativeMethods.POINT(sourceOffset.X, sourceOffset.Y);
                var size = new NativeMethods.SIZE(visibleBounds.Width, visibleBounds.Height);
                var blend = new NativeMethods.BLENDFUNCTION();
                blend.BlendOp = NativeMethods.AC_SRC_OVER;
                blend.BlendFlags = 0;
                blend.SourceConstantAlpha = 255;
                blend.AlphaFormat = NativeMethods.AC_SRC_ALPHA;

                NativeMethods.UpdateLayeredWindow(
                    Handle,
                    screenDc,
                    ref dst,
                    ref size,
                    memDc,
                    ref src,
                    0,
                    ref blend,
                    NativeMethods.ULW_ALPHA);
            }
            finally
            {
                if (oldBitmap != IntPtr.Zero)
                    NativeMethods.SelectObject(memDc, oldBitmap);
                if (hBitmap != IntPtr.Zero)
                    NativeMethods.DeleteObject(hBitmap);
                NativeMethods.DeleteDC(memDc);
                NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        private static void PremultiplyAndCopy(byte[] src, int stride, int width, int height, IntPtr dest)
        {
            // Source is BGRA in memory for Format32bppArgb on little-endian
            var destStride = width * 4;
            var row = new byte[destStride];
            for (var y = 0; y < height; y++)
            {
                var srcOffset = y * stride;
                for (var x = 0; x < width; x++)
                {
                    var i = srcOffset + x * 4;
                    var b = src[i];
                    var g = src[i + 1];
                    var r = src[i + 2];
                    var a = src[i + 3];

                    row[x * 4] = (byte)(b * a / 255);
                    row[x * 4 + 1] = (byte)(g * a / 255);
                    row[x * 4 + 2] = (byte)(r * a / 255);
                    row[x * 4 + 3] = a;
                }

                Marshal.Copy(row, 0, IntPtr.Add(dest, y * destStride), destStride);
            }
        }
    }
}
