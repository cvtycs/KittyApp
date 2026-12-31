using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BowCursor;

static partial class Checks
{
    [StructLayout(LayoutKind.Sequential)]
    struct IconInfo { public int Icon, X, Y; public IntPtr Mask, Color; }
    [DllImport("user32.dll")] static extern bool GetIconInfo(CursorFiles.CursorHandle handle, out IconInfo info);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr handle);

    static void Check(bool success, string message)
    {
        if (!success) throw new Exception(message);
    }

    public static void Png(Visual visual, string name, int w, int h)
    {
        var image = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        image.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using (var file = File.Create(name)) encoder.Save(file);
    }

    static void Artwork()
    {
        var p = Palette.All.First();
        var frames = Brand.Logo.Decoder.Frames;
        Check(Brand.Logo.IsFrozen && new[] { 16, 24, 32, 48, 64, 128, 256 }.All(size =>
            frames.Any(f => f.PixelWidth == size && f.PixelHeight == size)), "Missing KittyApp icon sizes");
        Check(ShellIconMap.Preview(ShellIconMap.Role("KittyApp.exe"), p, 32) == Brand.Logo,
            "Taskbar decoration must preserve the KittyApp logo");
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, 936, 600));
            dc.DrawImage(Ink.Banner(p), new Rect(0, 0, 936, 200));
            dc.DrawRectangle(Ink.Color("#261F2C"), null, new Rect(0, 404, 936, 196));
            int i = 0;
            foreach (var role in Role.Gallery)
            {
                dc.DrawImage(role.Draw(p), new Rect(25 + i % 9 * 102, 207 + i / 9 * 102, 84, 84));
                byte[] bytes = CursorFiles.Encode(role, p);
                string temp = "artifacts/" + role.FileName;
                File.WriteAllBytes(temp, bytes);
                foreach (int side in CursorFiles.Sizes)
                {
                    using (var handle = CursorFiles.Load(temp, side))
                    {
                        Check(GetIconInfo(handle, out var info), "Invalid handle");
                        try
                        {
                            Check(info.X == role.HotX(side) && info.Y == role.HotY(side), $"{role.Key} {side} got {info.X},{info.Y} expected {role.HotX(side)},{role.HotY(side)}");
                            if (side == 32 || side == 48)
                            {
                                var src = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(handle.DangerousGetHandle(), Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                                dc.DrawImage(src, new Rect(10 + i % 9 * 102 + (side == 32 ? 0 : 42), 436 + i / 9 * 90, side, side));
                            }
                        }
                        finally { DeleteObject(info.Mask); DeleteObject(info.Color); }
                    }
                }
                using (var cursor = CursorFiles.Preview(role, p, 32)) { }
                i++;
            }
        }
        Png(visual, "artifacts/Art.png", 936, 600);
        Console.WriteLine("OK    All 17 roles loaded via Win32 at 8 sizes, exact hot spots and preview handles.");
    }

    [STAThread]
    static int Main(string[] args)
    {
        System.Threading.Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("ru-RU");
        AppLanguage.Set(LanguageChoice.Windows);
        try
        {
            if (args.Length == 2 && (args[0] == "--install-test" || args[0] == "--restore-test"))
            {
                ChildStage(Guid.ParseExact(args[1], "N"), args[0] == "--install-test");
                return 0;
            }
            Directory.CreateDirectory("artifacts");
            if (args.Length == 1 && args[0] == "--ui") { Ui(); return 0; }
            Updates(args.Contains("--live"));
            Artwork();
            IconArtChecks();
            IconManagement();
            InstallationTests();
            CleanupTests();
            ShellRefreshTests();
            ShellLayoutTests();
            CompanionStartupTests();
            CompanionTests();
            TaskbarTrimTests();
            MachineFolderTests();
            Persistence();
            SeparateProcesses();
            if (args.Contains("--export")) Export();
            Ui();
            return 0;
        }
        catch (Exception e) { Console.WriteLine(e); return 1; }
    }
}
