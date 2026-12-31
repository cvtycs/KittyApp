using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Linq;
using Microsoft.Win32;
using BowCursor;

static partial class Checks
{
    static void Press(Button b)
    {
        Check(b.IsEnabled, "Button is disabled " + b.Name);
        b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    static void ProcessUi()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,
            new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }
    static void WaitForWork(MainWindow w)
    {
        var end = DateTime.UtcNow.AddSeconds(60);
        do
        {
            ProcessUi();
            System.Threading.Thread.Sleep(10);
        }
        while (!w.Frame.IsEnabled && DateTime.UtcNow < end);
        Check(w.Frame.IsEnabled, "GUI timeout");
        Check(!w.InfoPanel.IsVisible, w.InfoText.Text);
    }

    static void Ui()
    {
        System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        // Use WPF's base Application. BowCursor.App registers the real
        // daily check in OnStartup and must never be bootstrapped by tests.
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        string suffix = Guid.NewGuid().ToString("N");
        string path = @"Software\BowCursor-Test-" + suffix;
        string folder = Path.GetFullPath("artifacts/test-" + suffix);
        try
        {
            using (var test = Registry.CurrentUser.CreateSubKey(path))
            {
                using (var cursors = test.CreateSubKey(RegistrySnapshot.Cursors))
                    cursors.SetValue("", "Windows Default");
                var original = RegistrySnapshot.Capture(test).Encode();
                var manager = new SchemeManager(test, folder, () => { });
                var store = new UpdateStore(Path.Combine(folder, "App"));
                store.MarkCurrent();
                var pet = new CompanionStartup(test, store, (_, __) => { });
                string pref = Path.Combine(folder, "preferences.txt");
                MainWindow Create()
                {
                    var window = new MainWindow(manager, new IconManager(test, folder), pet, pref) { ShowActivated = false, ShowInTaskbar = false, Opacity = 0, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0 };
                    window.Show();
                    window.Width = 1000; window.Height = 728;
                    ProcessUi();
                    window.UpdateLayout();
                    return window;
                }
                var w = Create();
                void Render(string name)
                {
                    ProcessUi();
                    w.UpdateLayout();
                    Png(w.Frame, "artifacts/" + name + ".png", (int)Math.Round(w.Frame.ActualWidth), (int)Math.Round(w.Frame.ActualHeight));
                }
                Check(w.Gallery.Children.Count == 18 && w.Swatches.Children.Count == 6, "Gallery");
                Check(w.ApplyButton.IsEnabled && !w.RestoreButton.IsEnabled, "Initial state");
                Render("KittyApp");
                Press(w.IconTab);
                Render("Icons");
                Press((Button)((Grid)w.Packs.Children[0]).Children[0]);
                Check(w.Gallery.Children.Count == IconArt.Roles.Length + 1, "Icon gallery");
                Render("IconGallery");
                Press((Button)w.Gallery.Children[0]);
                Check(w.DialogTitle.Text == IconArt.Label(IconArt.Roles[0]), "Icon zoom");
                Press(w.DialogClose);
                Press(w.ApplyButton); WaitForWork(w);
                Check(w.ConfirmPanel.IsVisible && w.Locations.Children.Count > 0, "Review changes before applying");
                ((CheckBox)w.Locations.Children[0]).IsChecked = false;
                Press(w.ConfirmApply); WaitForWork(w);
                Check(w.RestoreButton.IsEnabled && original.SequenceEqual(RegistrySnapshot.Capture(test).Encode()), "Icons changed pointers");
                Press(w.RestoreButton); WaitForWork(w);
                Check(!w.RestoreButton.IsEnabled, "Icon restore");
                Press(w.ThemeTab);
                Render("Themes");
                Press((Button)((Grid)w.Packs.Children[0]).Children[0]);
                Check(w.Parts.Children.Count == 8, "Missing theme choices");
                Press((Button)w.Parts.Children[4]);
                Press((Button)w.Parts.Children[7]);
                Render("Customize");
                for (int i = 0; i < 4; i++) Press((Button)w.Parts.Children[i]);
                Press(w.ApplyButton); WaitForWork(w);
                Check(!w.TargetBox.IsVisible && w.CompanionNote.IsVisible, "Decoration-only consent");
                Press(w.ConfirmApply); WaitForWork(w);
                Check(!manager.ReadState().CanRestore && !new IconManager(test, folder).CanRestore &&
                    pet.Options == (Decorations.Taskbar | Decorations.Explorer), "Selected decorations only");
                for (int i = 0; i < 4; i++) Press((Button)w.Parts.Children[i]);
                Press((Button)w.Swatches.Children[4]);
                Press(w.ApplyButton); WaitForWork(w);
                Press(w.ConfirmApply); WaitForWork(w);
                Check(manager.ReadState().Active == Palette.All[4] && new IconManager(test, folder).Active == Palette.All[4], "Combined theme");
                Press(w.RestoreButton); WaitForWork(w);
                Check(!w.RestoreButton.IsEnabled && pet.Active == null && original.SequenceEqual(RegistrySnapshot.Capture(test).Encode()), "Theme restore");
                Press(w.CursorTab);
                Press((Button)((Grid)w.Packs.Children[0]).Children[0]);
                Press((Button)w.Swatches.Children[0]);
                Press(w.CatalogButton);
                Check(w.Packs.Children.Count == Catalog.Collections.Length && w.PackCount.Text == "1" &&
                    w.Hub.IsVisible && !w.ColorPicker.IsVisible, "One card for all Hello Kitty colors");
                Check(((Button)((Grid)w.Packs.Children[0]).Children[0]).Tag == Catalog.Collections[0], "Collection card");
                w.Search.Text = "Нет совпадения";
                Check(w.Packs.Children.Count == 0 && w.EmptyHub.IsVisible, "Empty results");
                w.Search.Text = "сирень";
                Check(w.Packs.Children.Count == 1, "Search by color returns its collection");
                Press((Button)((Grid)w.Packs.Children[0]).Children[0]);
                Check(w.PaletteName.Text == "Сирень", "Color search preselects the matching palette");
                Press(w.CatalogButton);
                Press((Button)((Grid)w.Packs.Children[0]).Children[1]);
                Press(w.ClearSearch);
                Press(w.OnlySaved);
                Check(w.Packs.Children.Count == 1, "Favorite filter");
                Press((Button)((Grid)w.Packs.Children[0]).Children[0]);
                Check(w.Gallery.IsVisible && w.ColorPicker.IsVisible && w.Swatches.Children.Count == 6, "Open color picker");
                foreach (Button swatch in w.Swatches.Children)
                {
                    Press(swatch);
                    Check(w.PaletteName.Text == ((Palette)swatch.Tag).Name, "Switch variant");
                }
                Check(original.SequenceEqual(RegistrySnapshot.Capture(test).Encode()), "Preview should not apply the theme");
                Press(w.CatalogButton);
                Press(w.OnlySaved);
                Press((Button)((Grid)w.Packs.Children[0]).Children[0]);
                Check(w.PaletteName.Text == "Сирень", "Keep last color on return");
                Press((Button)w.Swatches.Children[0]);
                Render("Gallery");
                w.Width = 755; w.Height = 565;
                Render("Compact");
                w.Width = 1000; w.Height = 728;
                Press(w.HelpButton);
                Render("Help");
                Press(w.DialogClose);
                Press(w.UpdatesButton);
                Render("Updates");
                Press(w.DialogClose);
                var notice = new UpdateNotice(UpdateStore.Current) { Opacity = 0 };
                notice.Show(); ProcessUi();
                Png((Border)notice.Content, "artifacts/Notice.png", 394, 132);
                notice.Close();
                Press((Button)w.Gallery.Children[0]);
                Check(w.Trial.Cursor != null, "Missing preview");
                Render("Detail");
                Press(w.DialogClose);
                Press(w.DarkMode);
                Press((Button)w.Swatches.Children[5]);
                Render("Lilac");
                Press(w.SettingsButton);
                Press((Button)w.Sizes.Children[1]);
                Render("Settings");
                var save = (Button)w.SettingsPanel.Children[w.SettingsPanel.Children.Count - 1];
                Press(save);
                Press(w.ApplyButton);
                WaitForWork(w);
                Check(!w.ApplyButton.IsEnabled && manager.ReadState().Size == 48 && manager.ReadState().Active == Palette.All[5], "Apply from UI");
                w.Close();
                w = Create();
                Check(!w.ApplyButton.IsEnabled && w.RestoreButton.IsEnabled && w.PaletteName.Text == Palette.All[5].Name, "Reopened UI");
                Press(w.OnlySaved);
                Check(w.Packs.Children.Count == 1, "Saved favorites");
                Press((Button)((Grid)w.Packs.Children[0]).Children[0]);
                Check(w.PaletteName.Text == "Сирень", "Keep installed color");
                Render("Applied");
                Press(w.RestoreButton);
                WaitForWork(w);
                Check(!w.RestoreButton.IsEnabled && original.SequenceEqual(RegistrySnapshot.Capture(test).Encode()), "Restore from UI");
                w.Close();
                string favorites = Path.Combine(folder, "favorites.txt");
                File.WriteAllLines(favorites, new[] { "kitty-v1-berry", "kitty-v1-lilac" });
                w = Create();
                Press(w.OnlySaved);
                Check(w.Packs.Children.Count == 1, "Legacy favorites merge");
                Press((Button)((Grid)w.Packs.Children[0]).Children[1]);
                Check(w.Packs.Children.Count == 0 && File.ReadAllText(favorites) == "", "Remove merged favorite");
                w.Close();
                Console.WriteLine("OK    UI: help, preview, color, size, background, apply, close and reopen, restore.");
            }
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(path, false);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            app.Shutdown();
        }
    }
}
