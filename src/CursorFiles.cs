using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32.SafeHandles;

namespace BowCursor
{
    internal static class CursorFiles
    {
        public static readonly int[] Sizes = { 128, 96, 80, 72, 64, 48, 40, 32 };

        // Average a supersampled premultiplied rendering before converting to
        // straight BGRA. Doing these steps in reverse darkens translucent edges.
        internal static byte[] Bitmap(DrawingImage picture, int side)
        {
            int ss = side <= 64 ? 4 : 2;
            int width = side * ss;
            var visual = new DrawingVisual();
            using (var c = visual.RenderOpen()) c.DrawImage(picture, new Rect(0, 0, width, width));
            var image = new RenderTargetBitmap(width, width, 96, 96, PixelFormats.Pbgra32);
            image.Render(visual);
            var src = new byte[width * width * 4];
            image.CopyPixels(src, width * 4, 0);
            int maskStride = (side + 31) / 32 * 4;
            int maskStart = 40 + side * side * 4;
            var dib = new byte[maskStart + maskStride * side];
            using (var w = new BinaryWriter(new MemoryStream(dib)))
            {
                w.Write(40); w.Write(side); w.Write(side * 2);
                w.Write((ushort)1); w.Write((ushort)32);
                // BI_RGB, sizeImage, pixels per meter, color table = 0.
            }
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    int a = 0, b = 0, g = 0, r = 0;
                    for (int dy = 0; dy < ss; dy++)
                    {
                        int i = ((y * ss + dy) * width + x * ss) * 4;
                        for (int dx = 0; dx < ss; dx++, i += 4)
                        {
                            b += src[i]; g += src[i + 1]; r += src[i + 2]; a += src[i + 3];
                        }
                    }
                    int row = side - 1 - y;
                    int dest = 40 + (row * side + x) * 4;
                    int alpha = (a + ss * ss / 2) / (ss * ss);
                    if (alpha == 0)
                    {
                        dib[maskStart + row * maskStride + x / 8] |= (byte)(128 >> (x % 8));
                        continue;
                    }
                    dib[dest] = (byte)Math.Min(255, (b * 255 + a / 2) / a);
                    dib[dest + 1] = (byte)Math.Min(255, (g * 255 + a / 2) / a);
                    dib[dest + 2] = (byte)Math.Min(255, (r * 255 + a / 2) / a);
                    dib[dest + 3] = (byte)alpha;
                }
            return dib;
        }

        public static byte[] Encode(Role role, Palette p, bool icon = false)
        {
            var sizes = icon ? new[] { 16, 24, 32, 48, 64, 128, 256 } : Sizes;
            var picture = role.Draw(p);
            using (var stream = new MemoryStream())
            using (var w = new BinaryWriter(stream))
            {
                w.Write((ushort)0);
                w.Write((ushort)(icon ? 1 : 2));
                w.Write((ushort)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                foreach (int side in sizes)
                {
                    byte[] data = Bitmap(picture, side);
                    w.Write((byte)side); w.Write((byte)side); w.Write((ushort)0);
                    w.Write((ushort)(icon ? 1 : role.HotX(side))); w.Write((ushort)(icon ? 32 : role.HotY(side)));
                    w.Write(data.Length); w.Write(offset);
                    long position = stream.Position;
                    stream.Position = offset; w.Write(data); offset += data.Length;
                    stream.Position = position;
                }
                return stream.ToArray();
            }
        }

        public static Dictionary<Role, byte[]> Pack(Palette p) => Role.All.ToDictionary(r => r, r => Encode(r, p));

        public static void WritePack(ZipArchive zip, string folder, Dictionary<Role, byte[]> files)
        {
            foreach (var pair in files)
                using (var output = zip.CreateEntry(folder + pair.Key.FileName, CompressionLevel.Optimal).Open())
                    output.Write(pair.Value, 0, pair.Value.Length);
        }

        public static Cursor Preview(Role role, Palette p, int side) =>
            Preview(PreviewBytes(role, role.Draw(p), side), side);

        internal static byte[] PreviewBytes(Role role, DrawingImage image, int side)
        {
            var dib = Bitmap(image, side);
            var bytes = new byte[4 + dib.Length];
            BitConverter.GetBytes((ushort)role.HotX(side)).CopyTo(bytes, 0);
            BitConverter.GetBytes((ushort)role.HotY(side)).CopyTo(bytes, 2);
            dib.CopyTo(bytes, 4);
            return bytes;
        }

        internal static Cursor Preview(byte[] bytes, int side)
        {
            var handle = CreateIconFromResourceEx(bytes, bytes.Length, false, 0x30000, side, side, 0);
            if (handle.IsInvalid) throw new Win32Exception();
            return CursorInteropHelper.Create(handle);
        }

        public static CursorHandle Load(string path, int size)
        {
            var handle = LoadImage(IntPtr.Zero, path, 2, size, size, 0x10);
            if (handle.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error(), Strings.WindowsOpenFailed + path);
            return handle;
        }

        internal sealed class CursorHandle : SafeHandleZeroOrMinusOneIsInvalid
        {
            public CursorHandle() : base(true) { }
            protected override bool ReleaseHandle() => DestroyCursor(handle);
        }

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern CursorHandle LoadImage(IntPtr instance, string path, int type, int width, int height, int flags);
        [DllImport("user32.dll", SetLastError = true)]
        static extern CursorHandle CreateIconFromResourceEx(byte[] data, int length, bool icon, uint version, int cx, int cy, int flags);
        [DllImport("user32.dll")]
        static extern bool DestroyCursor(IntPtr hCursor);
    }
}
