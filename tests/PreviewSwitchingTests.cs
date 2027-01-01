using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using BowCursor;
using Microsoft.Win32;

static partial class Checks
{
    static void PreviewSwitchingTests(string folder, RegistryKey hive, SchemeManager manager, CompanionStartup pet)
    {
        string file = Path.Combine(folder, "preview-test", "view.txt");
        MainWindow Open() => ShowForTest(new MainWindow(manager, new IconManager(hive, folder),
            pet, file, () => File.Delete(file)));
        var w = Open();
        void Category(int index) => Press((Button)((Panel)((Grid)w.Packs.Children[0]).Children[2]).Children[index]);
        void Color(int i) => Press((Button)w.Swatches.Children[i]);
        Image Icon() => (Image)((StackPanel)((Button)w.Gallery.Children[0]).Content).Children[0];
        try
        {
            w.Search.Text = "Vespe";
            var card = w.Packs.Children[0];
            w.Search.Text = "Vesper";
            Check(w.Packs.Children.Count == 1 && card == w.Packs.Children[0], "Keep equivalent search results");
            w.Search.Clear();
            Category(2);
            var part = (Button)w.Parts.Children[0];
            Press((Button)w.ThemeTools.Children[1]);
            Check(!w.ApplyButton.IsEnabled && w.GalleryCount.Text == "0 из 8", "Clear the parts selection");
            string before = System.Windows.Automation.AutomationProperties.GetName(part);
            Press(part);
            Check(w.ApplyButton.IsEnabled && w.GalleryCount.Text == "1 из 8" && w.Parts.Children[0] == part &&
                System.Windows.Automation.AutomationProperties.GetName(part) != before, "Keep the focused part and its accessible state");
            Press((Button)w.ThemeTools.Children[0]);
            Check(w.GalleryCount.Text == "8 из 8" && w.Parts.Children[0] == part, "Select all in place");
            Press(w.HomeTab);
            Category(1);
            Color(0);
            var image = Icon();
            var original = image.Source;
            Color(1);
            Check(Icon() == image && image.Source != original, "Keep icon tiles and change their art");
            Color(0);
            Check(Icon() == image && image.Source == original && original.IsFrozen, "Reuse the previous frozen gallery");
            Press(w.HomeTab);
            Category(0);
            var first = (Button)w.Gallery.Children[0];
            for (int i = 0; i < 12; i++)
            {
                Color(i % 2);
                Check(first == w.Gallery.Children[0] && w.Gallery.Children.Cast<Button>()
                    .Take(Role.Gallery.Length).All(b => b.Cursor != null), "All cursor previews survive recoloring");
            }
            Color(4);
            Press(w.LightMode);
            w.Close();
            Check(File.ReadAllLines(file).Take(2).SequenceEqual(new[] { Palette.All[4].Key, "light" }),
                "Closing immediately waits for the last preview, never an intermediate color");
            w = Open();
            Category(0);
            Check(w.PaletteName.Text == Palette.All[4].Name, "Reopen the saved color");
            Press(w.DarkMode);
            Color(0);
            Press(w.SettingsButton);
            Press(w.CleanupButton);
            Press(w.ConfirmCleanup);
            WaitForWork(w);
            w.Close();
            ProcessUi();
            Check(!File.Exists(file), "A queued preview cannot recreate cleaned settings");
        }
        finally { if (w.IsVisible) w.Close(); }
        Console.WriteLine("OK    Gallery: search reuse, theme selection, repeated colors, immediate close, reopen and reset.");
    }
}
