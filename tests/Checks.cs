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
        static bool SafeId(string id) => !string.IsNullOrEmpty(id) &&
            id.All(c => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_');
        var catalog = Catalog.Collections;
        var colors = Palette.All;
        Check(catalog.Length != 0 && catalog.Select(c => c.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() == catalog.Length &&
            catalog.All(c => SafeId(c.Id) && c.Variants.Length != 0 && c.Variants.All(v => v.Owner == c)) &&
            colors.Select(c => c.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count() == colors.Length &&
            colors.All(c => SafeId(c.Id) && !string.IsNullOrWhiteSpace(c.ColorName.Russian) &&
                !string.IsNullOrWhiteSpace(c.ColorName.English)), "Collections require unique stable IDs and localized palettes");
        foreach (var id in new[] { "berry", "cherry", "peach", "mint", "sky", "lilac" })
            Check(colors.Any(c => c.Key == "kitty-v1-" + id), "Published palette missing from sign-in reader: " + id);
        Check(Role.All.Select(r => r.FileName).Distinct(StringComparer.OrdinalIgnoreCase).Count() == Role.All.Length &&
            IconArt.Roles.Distinct(StringComparer.OrdinalIgnoreCase).Count() == IconArt.Roles.Length,
            "Cursor and icon paths must not collide");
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
        var gallery = new GalleryArt(p, false);
        foreach (int side in new[] { 32, 32, 48, 96, 128, 256, 64, 32 })
        {
            var role = Role.Gallery[0];
            var data = CursorFiles.PreviewBytes(role, gallery.Images[0], side);
            Check(BitConverter.ToInt32(data, 8) == side && BitConverter.ToInt32(data, 12) == side * 2 &&
                BitConverter.ToUInt16(data, 0) == role.HotX(side) && BitConverter.ToUInt16(data, 2) == role.HotY(side),
                "Preview size and hotspot at " + side);
            using (var preview = gallery.Pointer(0, side)) Check(preview != null, "Rebuild preview after DPI change");
        }
        Console.WriteLine("OK    All 17 roles loaded via Win32 at 8 sizes, exact hot spots and preview handles.");
    }

    [STAThread]
    static int Main(string[] args)
    {
        System.Threading.Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("ru-RU");
        AppLanguage.Set(LanguageChoice.Windows);
        try
        {
            if (args.Length == 2 && (args[0] == "--interrupt-theme" || args[0] == "--login-theme"))
            {
                SignInChild(Guid.ParseExact(args[1], "N"), args[0] == "--interrupt-theme");
                return 0;
            }
            if (args.Length == 2 && (args[0] == "--install-test" || args[0] == "--restore-test"))
            {
                ChildStage(Guid.ParseExact(args[1], "N"), args[0] == "--install-test");
                return 0;
            }
            Directory.CreateDirectory("artifacts");
            if (args.Length == 1 && args[0] == "--catalog")
            {
                CatalogPreview(false);
                CatalogPreview(true);
                return 0;
            }
            if (args.Length == 2 && (args[0] == "--sheet" || args[0] == "--collection"))
            {
                foreach (var color in Catalog.Collections.Single(c => c.Id == args[1]).Variants)
                    if (args[0] == "--sheet") ContactSheet(color);
                    else CheckPalette(color);
                return 0;
            }
            if (args.Length == 1 && args[0] == "--display") { CheckTestDisplay(); return 0; }
            if (args.Length == 1 && args[0] == "--taskbar") { TaskbarTrimTests(); TaskbarBackdropTests(); return 0; }
            if (args.Length == 1 && args[0] == "--login") { CompanionStartupTests(); DecorationLoginTests(); return 0; }
            if (args.Length == 1 && args[0] == "--ui") { Ui(); return 0; }
            bool headless = args.Contains("--headless");
            Updates(args.Contains("--live"));
            CollectionLineup();
            Artwork();
            IconArtChecks();
            IconManagement();
            InstallationTests();
            CleanupTests();
            ShellRefreshTests();
            ShellLayoutTests();
            CompanionStartupTests();
            if (!headless) DecorationLoginTests();
            CompanionTests();
            TaskbarTrimTests();
            TaskbarBackdropTests();
            MachineFolderTests();
            Persistence();
            SeparateProcesses();
            if (args.Contains("--export")) Export();
            if (!headless) Ui();
            return 0;
        }
        catch (Exception e) { Console.WriteLine(e); return 1; }
    }
}
