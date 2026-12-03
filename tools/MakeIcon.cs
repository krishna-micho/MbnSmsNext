using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace MbnSmsIcon
{
    internal static class Program
    {
        private static readonly int[] Sizes = new int[] { 16, 20, 24, 32, 40, 48, 64, 128, 256 };

        private static int Main(string[] args)
        {
            string outPath = args.Length > 0 ? args[0] : "app.ico";
            List<byte[]> frames = new List<byte[]>();

            foreach (int s in Sizes) frames.Add(DibFrame(Render(s), s));

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));

            using (FileStream fs = new FileStream(outPath, FileMode.Create, FileAccess.Write))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                bw.Write((short)0);      // reserved
                bw.Write((short)1);      // type: icon
                bw.Write((short)frames.Count);
                int offset = 6 + 16 * frames.Count;
                for (int i = 0; i < frames.Count; i++)
                {
                    int s = Sizes[i];
                    bw.Write((byte)(s >= 256 ? 0 : s));
                    bw.Write((byte)(s >= 256 ? 0 : s));
                    bw.Write((byte)0);
                    bw.Write((byte)0);
                    bw.Write((short)1);
                    bw.Write((short)32);
                    bw.Write(frames[i].Length);
                    bw.Write(offset);
                    offset += frames[i].Length;
                }
                for (int i = 0; i < frames.Count; i++) bw.Write(frames[i]);
            }

            Console.WriteLine("icon written: " + Path.GetFullPath(outPath) + " frames=" + frames.Count);
            return 0;
        }

        private static Bitmap Render(int size)
        {
            Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.Clear(Color.Transparent);

                float pad = Math.Max(0.0f, size * 0.035f);
                RectangleF outer = new RectangleF(pad, pad, size - pad * 2, size - pad * 2);
                float radius = size * 0.23f;

                using (GraphicsPath bg = RoundRect(outer, radius))
                {
                    if (size >= 24)
                    {
                        using (LinearGradientBrush lg = new LinearGradientBrush(outer,
                                   Color.FromArgb(255, 76, 194, 255), Color.FromArgb(255, 0, 90, 158), 55f))
                            g.FillPath(lg, bg);
                    }
                    else
                    {
                        using (SolidBrush sb = new SolidBrush(Color.FromArgb(255, 0, 103, 192)))
                            g.FillPath(sb, bg);
                    }
                }

                // speech bubble
                float bx = size * 0.24f;
                float by = size * 0.255f;
                float bw = size * 0.52f;
                float bh = size * 0.40f;
                RectangleF bubble = new RectangleF(bx, by, bw, bh);
                using (GraphicsPath bp = RoundRect(bubble, Math.Max(1.5f, size * 0.11f)))
                {
                    using (SolidBrush white = new SolidBrush(Color.FromArgb(255, 255, 255, 255)))
                        g.FillPath(white, bp);
                }
                // tail
                PointF[] tail = new PointF[]
                {
                    new PointF(bx + bw * 0.20f, by + bh - 1),
                    new PointF(bx + bw * 0.20f + Math.Max(2f, size * 0.10f), by + bh - 1),
                    new PointF(bx + bw * 0.10f, by + bh + size * 0.13f)
                };
                using (SolidBrush white = new SolidBrush(Color.FromArgb(255, 255, 255, 255)))
                    g.FillPolygon(white, tail);

                // three dots inside the bubble (skip on tiny sizes)
                if (size >= 24)
                {
                    float d = Math.Max(1.6f, size * 0.062f);
                    float cy = by + bh * 0.5f - d * 0.5f;
                    float cx = bx + bw * 0.30f;
                    float gap = bw * 0.20f;
                    using (SolidBrush dot = new SolidBrush(Color.FromArgb(255, 0, 103, 192)))
                    {
                        for (int i = 0; i < 3; i++)
                            g.FillEllipse(dot, cx + gap * i - d * 0.5f, cy, d, d);
                    }
                }
            }
            return bmp;
        }

        private static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            float d = radius * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private static byte[] DibFrame(Bitmap bmp, int size)
        {
            int rowSize = size * 4;
            int maskRow = ((size + 31) / 32) * 4;
            int maskSize = maskRow * size;
            byte[] data = new byte[40 + rowSize * size + maskSize];

            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                bw.Write(40);                 // biSize
                bw.Write(size);               // biWidth
                bw.Write(size * 2);           // biHeight (xor + and)
                bw.Write((short)1);           // biPlanes
                bw.Write((short)32);          // biBitCount
                bw.Write(0);                  // BI_RGB
                bw.Write(rowSize * size + maskSize);
                bw.Write(0); bw.Write(0); bw.Write(0); bw.Write(0);
                bw.Flush();
                Array.Copy(ms.ToArray(), data, 40);
            }

            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                byte[] row = new byte[rowSize];
                for (int y = 0; y < size; y++)
                {
                    IntPtr src = new IntPtr(bd.Scan0.ToInt64() + (long)y * bd.Stride);
                    System.Runtime.InteropServices.Marshal.Copy(src, row, 0, rowSize);
                    int dst = 40 + (size - 1 - y) * rowSize;
                    Buffer.BlockCopy(row, 0, data, dst, rowSize);
                }
            }
            finally
            {
                bmp.UnlockBits(bd);
            }
            return data;
        }
    }
}
