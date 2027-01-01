using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using BowCursor;

static partial class Checks
{
    static void CollectionLineup()
    {
        Check(Catalog.Collections.Where(c => c.HasTheme).Select(c => c.Id)
            .SequenceEqual(new[] { "kitty-v1", "kittyapp-v1", "dota-v1", "valorant-v1", "vesper-v1" }), "Desktop theme lineup");
        foreach (var query in new[] { "Whisper", "Виспер", "Vesper", "Лунное серебро" })
            Check(Catalog.Search(query, c => c.HasTheme).Single().Single().Key == "vesper-v1-silver", "Find Vesper " + query);
        Check(Catalog.Collections.Where(c => !c.HasTheme).SelectMany(c => c.Variants).Select(p => p.Key)
            .SequenceEqual(new[] { "mono-v1-ink", "pixel-v1-lime" }), "Standalone cursor and icon sets");
        Check(!Catalog.Palettes.Any(p => Catalog.RetiredKeys.Contains(p.Key)), "No retired packs in exports");
        foreach (var key in new[] { "honey-v1-nectar", "frost-v1-polar", "mixtape-v1-neon", "panda-v1-matcha" })
            Check(Catalog.RetiredKeys.Contains(key), "Keep restore support for " + key);
        foreach (var query in new[] { "Пчёлка", "Honeybee", "Иней", "Frost", "Микстейп", "Mixtape", "Панда", "Panda" })
            Check(!Catalog.Search(query, _ => true).Any(), "Retired search result for " + query);
        foreach (var query in new[] { "красный", "red" })
            Check(Catalog.Search(query, _ => true).SelectMany(g => g).Select(p => p.Key)
                .SequenceEqual(new[] { "dota-v1-dire", "valorant-v1-spike" }), "Red game themes " + query);
        foreach (var query in new[] { "розовый", "pink" })
        {
            var matches = Catalog.Search(query, _ => true).ToArray();
            Check(matches.SelectMany(group => group).Any(p => p.Key == "kittyapp-v1-ruby"), "Find Rose Quartz with " + query);
            Check(!matches.Any(g => g.Key.Art is ValorantArt || g.Key.Art is DotaArt), "Game themes are no longer pink");
        }
        foreach (var query in new[] { "чб", "минимализм", "черно-белый", "чёрно-белый", "black and white" })
            Check(Catalog.Search(query, _ => true).Any(g => g.Key.Id == "mono-v1"), "Find Mono with " + query);
        foreach (var query in new[] { "Пиксель", "Pixel Quest", "8-bit" })
            Check(Catalog.Search(query, _ => true).Any(g => g.Key.Id == "pixel-v1"), "Find Pixel Quest with " + query);
        Console.WriteLine("OK    Catalog: five desktop themes, Mono and Pixel Quest, retired pack search and restore keys.");
    }

    static void CollectionUi(MainWindow w, RegistryKey hive, string folder, SchemeManager manager, CompanionStartup pet)
    {
        var original = RegistrySnapshot.Capture(hive).Encode();
        Grid Card(Collection pack) => w.Packs.Children.Cast<Grid>().Single(c => ((Button)c.Children[0]).Tag == pack);
        foreach (var section in new[] { w.HomeTab, w.IconTab, w.CursorTab, w.ThemeTab })
        {
            Press(section);
            ProcessUi();
            var shown = w.Packs.Children.Cast<Grid>().Select(c => (Collection)((Button)c.Children[0]).Tag);
            var expected = Catalog.Collections.Where(c => section != w.ThemeTab || c.HasTheme);
            Check(shown.SequenceEqual(expected) && w.PackCount.Text == expected.Count().ToString(), "Pack count in " + section.Name);
        }
        foreach (var pack in Catalog.Collections.Where(c => c.Id != "kitty-v1"))
        {
            Press(w.HomeTab);
            w.Search.Text = pack.Name.English + " " + pack.Variants.Last().ColorName.Russian;
            Check(w.Packs.Children.Count == 1, "Bilingual search for " + pack.Title);
            var color = pack.Variants.Last();
            Press((Button)Card(pack).Children[1]);
            Press(w.OnlySaved);
            Check(Card(pack).IsVisible, "Favorite " + pack.Title);
            Press((Button)Card(pack).Children[1]);
            Press(w.HomeTab);
            w.Search.Text = pack.Name.Russian + " " + color.ColorName.English;
            Button Quick(int index) => (Button)((Panel)Card(pack).Children[2]).Children[index];
            Press(Quick(0));
            Check(w.PaletteName.Text == color.Name && w.Swatches.Children.Count == pack.Variants.Length &&
                w.Gallery.Children.Count == 18 && w.Gallery.Children.Cast<Button>().Take(17).All(b => b.Cursor != null),
                "Cursor previews " + pack.Id);
            foreach (var swatch in w.Swatches.Children.OfType<Button>())
            {
                var p = (Palette)swatch.Tag;
                Press(swatch);
                Check(w.Banner.ImageSource == p.Cover && p.Cover.IsFrozen, "Wrong cover " + p.Key);
                RenderFrame(w, p.Key + "-cursors");
            }
            if (pack.Variants.Length == 1)
            {
                Check(!w.Swatches.Children.OfType<Button>().Any() && w.Banner.ImageSource == color.Cover, "Single color preview");
                RenderFrame(w, color.Key + "-cursors");
            }
            if (!pack.HasTheme)
            {
                Press(w.ApplyButton); WaitForWork(w);
                Check(manager.ReadState().Active == color && pet.Active == null, "Standalone pointer pack " + color.Key);
            }
            Press(w.CatalogButton);
            Press(Quick(1));
            Check(w.Gallery.Children.Count == IconArt.Roles.Length + 1 && w.HeroTitle.Text == pack.Title, "Icon gallery " + pack.Title);
            RenderFrame(w, pack.Id + "-icons");
            if (!pack.HasTheme)
            {
                Press(w.ApplyButton); WaitForWork(w);
                Press(w.ConfirmApply); WaitForWork(w);
                Check(new IconManager(hive, folder).Active == color && pet.Active == null, "Standalone icon pack " + color.Key);
                Press(w.RestoreButton); WaitForWork(w);
                Check(manager.ReadState().Active == color && !new IconManager(hive, folder).CanRestore, "Restore icons independently");
                Press(w.CatalogButton);
                Check(((UniformGrid)Card(pack).Children[2]).Children.Count == 2, "Pack has only two categories");
                Press((Button)Card(pack).Children[0]);
                Press(w.RestoreButton); WaitForWork(w);
                Check(original.SequenceEqual(RegistrySnapshot.Capture(hive).Encode()), "Standalone restore " + color.Key);
                Console.WriteLine("OK    UI: standalone cursor and icon packs " + pack.Title);
                continue;
            }
            Press(w.CatalogButton);
            Press(Quick(2));
            Press((Button)w.ThemeTools.Children[0]);
            Check(w.Parts.Children.Count == 8 && w.GalleryCount.Text == "8 из 8", "Full theme " + pack.Title);
            RenderFrame(w, pack.Id + "-theme");
            // Recolor an already applied theme. Restoring afterwards must
            // return to the original desktop, not the previous variant.
            foreach (var target in pack.Variants)
            {
                if (pack.Variants.Length > 1)
                    Press(w.Swatches.Children.OfType<Button>().Single(b => b.Tag == target));
                else
                    Check(!w.Swatches.Children.OfType<Button>().Any() && w.PaletteName.Text == target.Name &&
                        w.HeroSubtitle.Text == Strings.PickParts,
                        "A single-color theme is ready without choosing a swatch");
                Check(w.Banner.ImageSource == target.Cover, "Theme cover " + target.Key);
                Press(w.ApplyButton); WaitForWork(w);
                Press(w.ConfirmApply); WaitForWork(w);
                Check(pet.Active == target && manager.ReadState().Active == target && manager.HasCurrentArrow(target) &&
                    new IconManager(hive, folder).Active == target, "Apply all parts " + target.Key);
                Console.WriteLine("OK    UI: all eight parts applied for " + target.Label);
            }
            if (pack.Art is KittyAppArt || pack.Art is DotaArt || pack.Art is ValorantArt)
            {
                var arrow = Role.All[0];
                var file = manager.PathFor(color, arrow);
                File.WriteAllBytes(file, CursorFiles.Encode(arrow, Palette.All[1]));
                Check(manager.ReadState().Active == color && !manager.HasCurrentArrow(color), "Recognize earlier artwork under the same key");
                manager.Apply(color, 32, CursorFiles.Pack(color));
                Check(manager.HasCurrentArrow(color), "Reapply the updated artwork without changing its key");
            }
            Press(w.RestoreButton); WaitForWork(w);
            Check(!w.RestoreButton.IsEnabled && pet.Active == null && original.SequenceEqual(RegistrySnapshot.Capture(hive).Encode()),
                "Restore " + color.Key);
            Console.WriteLine("OK    UI: search, save, preview, apply and restore " + pack.Title);
        }
    }

    // Review the same vector sources Windows receives, at gallery and desktop scale.
    static void ContactSheet(Palette p)
    {
        var visual = new DrawingVisual();
        const int width = 936;
        var dark = Ink.Color("#1A1D29");
        var light = Ink.Color("#F1F4F9");
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(dark, null, new Rect(0, 0, width, 1200));
            dc.DrawImage(p.Cover, new Rect(0, 0, width, 200));
            dc.DrawImage(Companion.Badge(p), new Rect(30, 71, 62, 58));
            void Title(string text, double y, int size, Brush brush) =>
                dc.DrawText(new FormattedText(text, System.Globalization.CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight, new Typeface("Segoe UI Semibold"), size, brush, 1.0), new Point(110, y));
            Title(p.Owner.Name.English, 60, 33, Brushes.White);
            Title(p.ColorName.English, 109, 20, p.Main);
            dc.DrawRectangle(light, null, new Rect(0, 360, width, 54));
            dc.DrawRectangle(light, null, new Rect(0, 954, width, 96));
            int i = 0;
            foreach (var role in Role.Gallery)
            {
                var image = role.Draw(p);
                dc.DrawImage(image, new Rect(18 + i % 9 * 104, 210 + i / 9 * 76, 64, 64));
                dc.DrawImage(image, new Rect(20 + i * 54, 371, 32, 32));
                i++;
            }
            i = 0;
            foreach (var name in IconArt.Roles)
            {
                dc.DrawImage(IconArt.Preview(name, p, 70), new Rect(13 + i % 11 * 85, 426 + i / 11 * 88, 70, 70));
                dc.DrawImage(IconArt.Preview(name, p, 32), new Rect(14 + i % 21 * 44, 954 + i / 21 * 32, 32, 32));
                dc.DrawImage(IconArt.Preview(name, p, 16), new Rect(8 + i % 30 * 31, 1060 + i / 30 * 24, 16, 16));
                i++;
            }
            dc.DrawImage(TaskbarTrim.Preview(p, width, 80, true), new Rect(0, 1120, width, 80));
        }
        Png(visual, "artifacts/" + p.Key + ".png", width, 1200);
    }

    static void CheckCursorFile(string path, Role role, byte[] bytes)
    {
        File.WriteAllBytes(path, bytes);
        foreach (var size in CursorFiles.Sizes)
        using (var h = CursorFiles.Load(path, size))
        {
            Check(GetIconInfo(h, out var info), "Missing icon info");
            DeleteObject(info.Color); DeleteObject(info.Mask);
            Check(info.X == role.HotX(size) && info.Y == role.HotY(size), "Hotspot mismatch " + role.Key);
            if (role.Tip.Y != 32)
            {
                var image = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                    h.DangerousGetHandle(), Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                var pixel = new byte[4];
                image.CopyPixels(new Int32Rect(info.X, info.Y, 1, 1), pixel, 4, 0);
                Check(pixel[3] > 64, "Tip is transparent " + role.Key + " " + size);
            }
        }
    }

    static void CheckIconFile(string path, string name, byte[] bytes)
    {
        File.WriteAllBytes(path, bytes);
        foreach (int side in IconArt.Sizes)
        {
            var h = LoadIconFile(IntPtr.Zero, path, 1, side, side, 0x10);
            Check(h != IntPtr.Zero, $"LoadImage failed for {name} at {side}");
            FreeIcon(h);
        }
    }

    static void CheckPalette(Palette p, ZipArchive cursors = null, ZipArchive icons = null,
        ZipArchive legacyCursors = null, ZipArchive legacyIcons = null)
    {
        ContactSheet(p);
        var pointers = CursorFiles.Pack(p);
        var images = IconArt.Pack(p);
        if (p.Art is MonoArt)
            foreach (var file in pointers.Values.Concat(images.Values)) CheckMonochrome(file);
        var keys = new HashSet<string>();
        var path = Path.Combine("artifacts", Guid.NewGuid().ToString("N"));
        try
        {
            foreach (var pair in pointers)
            {
                Check(keys.Add(Releases.Digest(pair.Value)), "Identical pointer " + pair.Key.Key);
                CheckCursorFile(path + ".cur", pair.Key, pair.Value);
            }
            foreach (var pair in images)
            {
                Check(keys.Add(Releases.Digest(pair.Value)), "Identical icon " + pair.Key);
                CheckIconFile(path + ".ico", pair.Key, pair.Value);
            }
            if (cursors != null) CursorFiles.WritePack(cursors, p.Folder, pointers);
            if (icons != null) IconArt.WritePack(icons, p.Folder, images);
            if (p.Owner.Id == "kitty-v1" && legacyCursors != null)
            {
                CursorFiles.WritePack(legacyCursors, p.Folder, pointers);
                IconArt.WritePack(legacyIcons, p.Folder, images);
            }
        }
        finally
        {
            File.Delete(path + ".cur");
            File.Delete(path + ".ico");
        }
        Console.WriteLine($"OK    {p.Label}: {pointers.Count} CUR x {CursorFiles.Sizes.Length}, {images.Count} ICO x {IconArt.Sizes.Length} via Win32.");
    }

    static void CheckMonochrome(byte[] file)
    {
        int frames = BitConverter.ToUInt16(file, 4);
        for (int i = 0; i < frames; i++)
        {
            int offset = BitConverter.ToInt32(file, 6 + 16 * i + 12);
            int header = BitConverter.ToInt32(file, offset);
            int side = BitConverter.ToInt32(file, offset + 4);
            Check(header == 40 && BitConverter.ToUInt16(file, offset + 14) == 32, "Expected BGRA icon or cursor");
            int start = offset + header;
            for (int k = start; k < start + side * side * 4; k += 4)
                Check(file[k] == file[k + 1] && file[k] == file[k + 2], "Mono must contain only neutral pixels");
        }
    }
}
