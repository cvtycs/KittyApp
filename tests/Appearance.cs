using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Microsoft.Win32;
using BowCursor;

static partial class Checks
{
    static void AppearanceUi(RegistryKey test, string folder)
    {
        Directory.CreateDirectory(folder);
        var source = Path.Combine(folder, "sample.png");
        var copy = Path.Combine(folder, AppearanceOptions.PictureName);
        var defaults = new AppearanceOptions();
        var original = RegistrySnapshot.Capture(test).Encode();
        var art = new DrawingVisual();
        using (var dc = art.RenderOpen())
        {
            dc.DrawRectangle(new LinearGradientBrush(Colors.MidnightBlue, Colors.SlateBlue, 40), null, new Rect(0, 0, 320, 220));
            dc.DrawEllipse(Brushes.LightSteelBlue, null, new Point(272, 109), 37, 37);
            dc.DrawEllipse(Brushes.MediumPurple, null, new Point(165, 250), 190, 96);
        }
        Png(art, source, 320, 220);
        var picture = AppearanceOptions.ReadPicture(source);

        void Visit(Action<MainWindow> run)
        {
            var pet = new CompanionStartup(test, new UpdateStore(Path.Combine(folder, "App")), (_, __) => { });
            var w = ShowForTest(new MainWindow(new SchemeManager(test, folder, () => { }),
                new IconManager(test, folder), pet, Path.Combine(folder, "view.txt")));
            try { run(w); }
            finally { w.Close(); }
        }

        Color Paint(MainWindow w, string key) => ((SolidColorBrush)w.FindResource(key)).Color;
        var initial = default(Color);
        var selected = default(Color);
        double expanded = 0;
        Visit(w =>
        {
            var pane = w.Studio;
            initial = Paint(w, "Accent");
            expanded = w.Navigation.ActualWidth;
            Check(!w.Wallpaper.IsVisible && !w.StudioLayer.IsVisible, "No automatic wallpaper or open studio");
            Press(w.PaletteButton);
            Check(w.StudioLayer.IsVisible && pane.StylePage.IsVisible &&
                pane.Themes.Children.Count == AppearanceOptions.Themes.Length, "Open appearance from title bar");
            RenderFrame(w, "Appearance");
            Press(pane.BackgroundTab);
            ProcessUi();
            Check(pane.EmptyPicture.IsVisible && !pane.StylePage.IsVisible, "Background tab without a picture");
            RenderFrame(w, "Background");
            Press(pane.EffectsTab);
            ProcessUi();
            Check(pane.EffectsPage.IsVisible && !pane.BackgroundPage.IsVisible, "Effects tab");
            RenderFrame(w, "Effects");
            Press(pane.ClosePane);
            Check(!w.StudioLayer.IsVisible, "Close appearance");

            Press(w.SettingsButton);
            w.ShowHotspot.IsChecked = true;
            Press(w.SettingsAppearance);
            Check(w.StudioLayer.IsVisible && !w.Overlay.IsVisible, "Open appearance from settings");
            Press(pane.Done);
            Check(w.SettingsPanel.IsVisible && w.ShowHotspot.IsChecked == true,
                "Preserve pending settings during appearance editing");
            Press(w.DialogClose);

            Press(w.AppearanceButton);
            Press(pane.StyleTab);
            pane.Hex.Text = "#FFFFFF";
            Check(Paint(w, "Accent") == Colors.White, "Apply a custom accent");
            pane.Hex.Text = "#ZZZZZZ";
            Check(Paint(w, "Accent") == Colors.White, "Invalid accent leaves the previous color intact");
            Press((Button)pane.Themes.Children[2]);
            selected = Paint(w, "Accent");
            Check(selected != initial && selected != Colors.White && !w.Wallpaper.IsVisible,
                "Choosing a theme restores its own accent without setting a picture");
            Press(pane.SolidMode);
            Check(Paint(w, "Sidebar").A == 255, "Solid panels are opaque");
            Press(pane.GlassMode);
            pane.Transparency.Value = 50;
            Check(Paint(w, "Sidebar").A == 128, "Glass transparency updates live");
            Press(pane.BackgroundTab);
            ProcessUi();
            w.SetPicture(picture);
            File.Delete(source);
            Check(w.Wallpaper.IsVisible && File.Exists(copy), "An imported picture has an independent copy");
            ExpectFailure(() => w.SetPicture(Array.Empty<byte>()));
            Check(w.Wallpaper.IsVisible && File.ReadAllBytes(copy).SequenceEqual(picture), "Invalid import keeps the previous wallpaper");
            pane.PictureVisibility.Value = 70;
            pane.Blur.Value = 5;
            Press(pane.StyleTab);
            pane.Frost.Value = 20;
            Press(pane.Done);
            var saved = AppearanceOptions.Read(folder);
            Check(!w.StudioLayer.IsVisible && saved.Theme == 2 && saved.Glass && saved.Transparency == 50 &&
                saved.Frost == 20 && saved.Visibility == 70 && saved.Blur == 5, "Done flushes appearance settings");
            RenderFrame(w, "DemoGlass");

            Press(w.CollapseMenu);
            ProcessUi();
            Check(w.Navigation.ActualWidth < expanded && w.AppearanceButton.IsVisible, "Compact sidebar keeps appearance accessible");
            Press(w.IconTab);
            Check(Selector.GetIsSelected(w.IconTab) && w.Hub.IsVisible && w.Wallpaper.IsVisible,
                "Compact navigation keeps the chosen wallpaper across sections");
            Press(w.HomeTab);
            Press(w.AppearanceButton);
            Press(pane.EffectsTab);
            ProcessUi();
            Press(pane.Flip);
            Press(pane.Snow);
            foreach (var toggle in new[] { pane.Animate, pane.Ornaments })
            {
                toggle.IsChecked = false;
                toggle.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
            }
            Check(!w.Jewelry.IsVisible, "Ornaments can be hidden immediately");
            // Close with unsaved edits still in the debounce interval.
        });
        Visit(w =>
        {
            var pane = w.Studio;
            Check(w.Wallpaper.IsVisible && Paint(w, "Accent") == selected && w.Navigation.ActualWidth < expanded,
                "Restore the local picture, theme and compact sidebar after restart");
            Press(w.AppearanceButton);
            Press(pane.EffectsTab);
            ProcessUi();
            Check(pane.Animate.IsChecked == false && pane.Ornaments.IsChecked == false && !w.Jewelry.IsVisible &&
                Selector.GetIsSelected(pane.Flip) && Selector.GetIsSelected(pane.Snow),
                "Closing the window flushes pending effects");
            Press(pane.BackgroundTab);
            ProcessUi();
            Check(pane.PictureVisibility.Value == 70 && pane.Blur.Value == 5, "Restore wallpaper controls");
            Press(pane.RemovePicture);
            Check(!w.Wallpaper.IsVisible && !File.Exists(copy) && pane.EmptyPicture.IsVisible && Paint(w, "Accent") == selected,
                "Remove only the picture and retain the window theme");
            File.WriteAllBytes(source, picture);
            w.SetPicture(AppearanceOptions.ReadPicture(source));
            Press(pane.ResetLook);
            Check(!w.Wallpaper.IsVisible && !File.Exists(copy) && File.ReadAllBytes(source).SequenceEqual(picture) &&
                Paint(w, "Accent") == initial, "Reset clears the owned copy and preserves the source");
        });

        Visit(w =>
        {
            var saved = AppearanceOptions.Read(folder);
            Check(!w.Wallpaper.IsVisible && Paint(w, "Accent") == initial && w.Navigation.ActualWidth == expanded &&
                saved.Theme == defaults.Theme && saved.Glass == defaults.Glass && saved.Transparency == defaults.Transparency &&
                saved.Frost == defaults.Frost && saved.Visibility == defaults.Visibility && saved.Blur == defaults.Blur &&
                saved.Motion == defaults.Motion && saved.Jewelry == defaults.Jewelry &&
                saved.Transition == defaults.Transition && saved.Particles == defaults.Particles, "Reset persists across restart");
        });
        File.WriteAllText(Path.Combine(folder, AppearanceOptions.FileName), "{invalid-json");
        File.WriteAllBytes(copy, new byte[] { 1, 2, 3, 4 });
        Visit(w => Check(!w.Wallpaper.IsVisible && Paint(w, "Accent") == initial &&
            w.Jewelry.IsVisible, "Open safely with a damaged picture and settings"));
        Check(original.SequenceEqual(RegistrySnapshot.Capture(test).Encode()), "Window appearance does not change Windows cursors");
        Console.WriteLine("OK    UI: appearance, glass, wallpaper, compact navigation, effects, restart and reset.");
    }
}
