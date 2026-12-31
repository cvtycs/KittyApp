using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BowCursor;

static partial class Checks
{
    [DllImport("user32.dll", EntryPoint = "LoadImageW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern IntPtr LoadIconFile(IntPtr hInstance, string path, int type, int width, int height, int flags);
    [DllImport("user32.dll", EntryPoint = "DestroyIcon")]
    static extern bool FreeIcon(IntPtr icon);

    static void IconArtChecks()
    {
        var roles = new[] { "hub" }.Concat(IconArt.Roles).ToArray();
        int cols = 6, w = cols * 130, h = ((roles.Length + cols - 1) / cols) * 146;
        var visual = new DrawingVisual();
        string path = Path.GetFullPath("artifacts/preview-" + Guid.NewGuid().ToString("N") + ".ico");
        try
        {
            using (var dc = visual.RenderOpen())
            {
                for (int i = 0; i < roles.Length; i++)
                {
                    int x = i % cols * 130, y = i / cols * 146;
                    string role = roles[i];
                    dc.DrawRectangle(Brushes.White, null, new Rect(x, y, 130, 102));
                    dc.DrawRectangle(Ink.Plum, null, new Rect(x, y + 102, 130, 44));
                    File.WriteAllBytes(path, IconArt.FileBytes(role, Palette.All[0]));
                    foreach (int side in IconArt.Sizes)
                    {
                        var icon = LoadIconFile(IntPtr.Zero, path, 1, side, side, 0x10);
                        Check(icon != IntPtr.Zero, $"LoadImage failed for {role} at {side}");
                        try
                        {
                            if (side == 16 || side == 24 || side == 32 || side == 40 || side == 96)
                            {
                                var image = Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty,
                                    BitmapSizeOptions.FromEmptyOptions());
                                Check(image.PixelWidth == side && image.PixelHeight == side, "Wrong icon dimensions");
                                int dx = side == 16 ? 4 : side == 24 ? 24 : side == 32 ? 52 : side == 40 ? 88 : 17;
                                dc.DrawImage(image, new Rect(x + dx, y + (side == 96 ? 3 : 124 - side / 2), side, side));
                            }
                        }
                        finally { FreeIcon(icon); }
                    }
                }
                for (int i = 0; i < Palette.All.Length; i++)
                    dc.DrawImage(IconArt.Preview("hub", Palette.All[i], 56),
                        new Rect(w - 382 + 63 * i, h - 126, 56, 56));
            }
            Png(visual, "artifacts/IconArt.png", w, h);
            Console.WriteLine($"OK    {roles.Length} icon files at {IconArt.Sizes.Length} sizes loaded via Win32.");
        }
        finally { File.Delete(path); }
    }
}
