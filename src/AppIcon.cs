using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using ImageSource = System.Windows.Media.ImageSource;

namespace MbnSmsNext
{
    /// <summary>
    /// 全程序唯一的图标画法：窗口左上角、任务栏/开始菜单（app.ico）、托盘普通与未读状态
    /// 都由这里生成，保证三处看起来是同一个图标。
    /// 造型：Win11 风格的圆角方块 + 白色对话气泡，简洁、无文字、16px 下也清楚。
    /// </summary>
    public static class AppIcon
    {
        // 主色（跟随强调色传入，默认 Win11 蓝）
        public static readonly Color Light = Color.FromArgb(0x00, 0x67, 0xC0);
        public static readonly Color Dark = Color.FromArgb(0x4C, 0xC2, 0xFF);
        public static readonly Color Alert = Color.FromArgb(0xE8, 0x11, 0x23);

        /// <summary>画一张图标位图。size 为像素；badge=true 时右下角加未读红点。</summary>
        public static Bitmap Draw(int size, Color accent, bool badge)
        {
            if (size < 8) size = 8;
            Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);

                float r = size * 0.225f;
                RectangleF box = new RectangleF(size * 0.055f, size * 0.055f, size * 0.89f, size * 0.89f);

                // 圆角底：小尺寸用纯色保证锐利，大尺寸加一点竖向渐变增强质感
                using (GraphicsPath path = Round(box, r))
                {
                    if (size >= 40)
                    {
                        Color top = Lighten(accent, 0.20f);
                        using (LinearGradientBrush lg = new LinearGradientBrush(
                            new RectangleF(0, 0, size, size), top, accent, LinearGradientMode.Vertical))
                            g.FillPath(lg, path);
                    }
                    else
                    {
                        using (SolidBrush sb = new SolidBrush(accent)) g.FillPath(sb, path);
                    }
                }

                // 白色对话气泡
                float bw = size * 0.56f, bh = size * 0.40f;
                RectangleF bubble = new RectangleF((size - bw) / 2f, size * 0.265f, bw, bh);
                using (GraphicsPath bp = Round(bubble, size * 0.105f))
                using (SolidBrush wb = new SolidBrush(Color.White))
                {
                    g.FillPath(wb, bp);
                }
                // 气泡尾巴（左下）
                PointF[] tail = new PointF[]
                {
                    new PointF(size * 0.335f, bubble.Bottom - size * 0.01f),
                    new PointF(size * 0.335f, bubble.Bottom + size * 0.135f),
                    new PointF(size * 0.475f, bubble.Bottom - size * 0.01f)
                };
                using (SolidBrush wb = new SolidBrush(Color.White)) g.FillPolygon(wb, tail);

                // 未读红点
                if (badge && size >= 16)
                {
                    float d = size * 0.34f;
                    RectangleF dot = new RectangleF(size - d - size * 0.010f, size - d - size * 0.010f, d, d);
                    using (SolidBrush ring = new SolidBrush(accent))
                    using (GraphicsPath rp = Round(new RectangleF(dot.X - size * 0.02f, dot.Y - size * 0.02f, dot.Width + size * 0.04f, dot.Height + size * 0.04f), (dot.Width + size * 0.04f) / 2f))
                        g.FillPath(ring, rp);
                    using (SolidBrush red = new SolidBrush(Alert))
                        g.FillEllipse(red, dot);
                }
            }
            return bmp;
        }

        /// <summary>托盘用：普通图标。</summary>
        public static Icon Render(Color accent)
        {
            using (Bitmap bmp = Draw(32, accent, false))
                return IconFromBitmap(bmp);
        }

        /// <summary>托盘用：有未读时的图标（同一造型 + 红点）。</summary>
        public static Icon RenderBadge(Color accent)
        {
            using (Bitmap bmp = Draw(32, accent, true))
                return IconFromBitmap(bmp);
        }

        private static Icon IconFromBitmap(Bitmap bmp)
        {
            IntPtr h = bmp.GetHicon();
            try
            {
                // Copy 一份，避免调用方 Dispose 位图后句柄失效
                using (Icon tmp = Icon.FromHandle(h))
                    return (Icon)tmp.Clone();
            }
            finally
            {
                DestroyIcon(h);
            }
        }

        /// <summary>窗口左上角/关于页用的 WPF 图像。</summary>
        public static ImageSource Image(int size, Color accent, bool badge)
        {
            using (Bitmap bmp = Draw(size, accent, badge))
            {
                IntPtr h = bmp.GetHbitmap(Color.FromArgb(0));
                try
                {
                    BitmapSource src = Imaging.CreateBitmapSourceFromHBitmap(
                        h, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    src.Freeze();
                    return src;
                }
                finally
                {
                    DeleteObject(h);
                }
            }
        }

        /// <summary>导出多尺寸 .ico（16/20/24/32/40/48/64/128/256）。</summary>
        public static void WriteIco(string path, Color accent, int[] sizes)
        {
            if (sizes == null || sizes.Length == 0) sizes = new int[] { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
            List<byte[]> frames = new List<byte[]>();
            foreach (int s in sizes)
            {
                using (Bitmap bmp = Draw(s, accent, false))
                    frames.Add(DibFrame(bmp));
            }

            using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (BinaryWriter w = new BinaryWriter(fs))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)frames.Count);
                int offset = 6 + 16 * frames.Count;
                for (int i = 0; i < frames.Count; i++)
                {
                    int s = sizes[i];
                    w.Write((byte)(s >= 256 ? 0 : s));
                    w.Write((byte)(s >= 256 ? 0 : s));
                    w.Write((byte)0); w.Write((byte)0);
                    w.Write((short)1); w.Write((short)32);
                    w.Write(frames[i].Length);
                    w.Write(offset);
                    offset += frames[i].Length;
                }
                foreach (byte[] f in frames) w.Write(f);
            }
        }

        private static byte[] DibFrame(Bitmap bmp)
        {
            int w = bmp.Width, h = bmp.Height;
            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                bw.Write(40); bw.Write(w); bw.Write(h * 2);
                bw.Write((short)1); bw.Write((short)32);
                bw.Write(0); bw.Write(w * h * 4);
                bw.Write(0); bw.Write(0); bw.Write(0); bw.Write(0);
                for (int y = h - 1; y >= 0; y--)
                    for (int x = 0; x < w; x++)
                    {
                        Color c = bmp.GetPixel(x, y);
                        bw.Write(c.B); bw.Write(c.G); bw.Write(c.R); bw.Write(c.A);
                    }
                int maskRow = ((w + 31) / 32) * 4;
                for (int y = 0; y < h; y++) bw.Write(new byte[maskRow]);
                bw.Flush();
                return ms.ToArray();
            }
        }

        private static Color Lighten(Color c, float amount)
        {
            return Color.FromArgb(c.A,
                (int)Math.Min(255, c.R + (255 - c.R) * amount),
                (int)Math.Min(255, c.G + (255 - c.G) * amount),
                (int)Math.Min(255, c.B + (255 - c.B) * amount));
        }

        private static GraphicsPath Round(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            float d = radius * 2f;
            if (d <= 0) { p.AddRectangle(r); p.CloseFigure(); return p; }
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr handle);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);
    }
}
