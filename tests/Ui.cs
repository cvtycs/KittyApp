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
    static void WaitForWork(MainWindow w, bool expectDialog = false)
    {
        var end = DateTime.UtcNow.AddSeconds(60);
        do
        {
            ProcessUi();
            System.Threading.Thread.Sleep(10);
        }
        while (!w.Frame.IsEnabled && DateTime.UtcNow < end);
        Check(w.Frame.IsEnabled, "GUI timeout");
        Check(w.InfoPanel.IsVisible == expectDialog, w.InfoText.Text);
    }

    static MainWindow ShowForTest(MainWindow window)
    {
        PrepareTestWindow(window);
        window.Show();
        window.Width = 1000; window.Height = 728;
        ProcessUi();
        window.UpdateLayout();
        return window;
    }

    static void RenderFrame(MainWindow w, string name)
    {
        ProcessUi();
        w.UpdateLayout();
        Png(w.Frame, "artifacts/" + name + ".png", (int)Math.Round(w.Frame.ActualWidth), (int)Math.Round(w.Frame.ActualHeight));
    }

    // Fit seven collection cards into the catalog screenshot.
    static void RenderCatalog(MainWindow w, string name)
    {
        double width = w.Width, height = w.Height;
        w.Width = 1420; w.Height = 956;
        RenderFrame(w, name);
        w.Width = width; w.Height = height;
        ProcessUi();
    }

    static void UpdateUi(Func<Action, MainWindow> create, string folder)
    {
        // No real process, scheduler or network, even when running as administrator.
        var store = new UpdateStore(Path.Combine(folder, "UpdateUi")) { Enabled = false };
        var current = UpdateStore.Current;
        var next = new Version(current.Major, current.Minor, current.Build + 1);
        int launches = 0;
        using (var finish = new System.Threading.ManualResetEventSlim())
        {
            var hub = create(() => finish.Wait());
            CheckUpdateDisplay(hub);
            hub.StartUpdates(store, () =>
            {
                // Simulate another restart request while the first one is launching.
                if (++launches == 1) hub.RestartForUpdate();
                return true;
            });
            try
            {
                Press(hub.SettingsButton);
                Press(hub.CleanupButton);
                Press(hub.ConfirmCleanup);
                Check(!hub.Frame.IsEnabled && !hub.RestartForUpdate() && launches == 0 && hub.IsVisible,
                    "A busy hub must finish its work before starting an update");
            }
            finally { finish.Set(); }
            WaitForWork(hub);
            var notice = hub.ShowUpdate(next, PrepareTestWindow);
            bool hubClosed = false, noticeClosed = false;
            hub.Closed += (_, __) => hubClosed = true;
            notice.Closed += (_, __) => noticeClosed = true;
            Press(notice.OpenButton);
            Check(!hub.RestartForUpdate(), "A queued second click cannot restart a closed hub");
            ProcessUi();
            Check(launches == 1 && hubClosed && noticeClosed,
                "The update notice must launch once and close both the notice and the old hub");
        }

        var retry = create(null);
        int attempts = 0;
        const string failure = "Simulated update launch failure";
        retry.StartUpdates(store, () =>
        {
            if (++attempts == 1) throw new IOException(failure);
            return attempts == 3;
        });
        Press(retry.UpdatesButton);
        Check(!retry.RestartForUpdate() && retry.IsVisible && retry.CheckStatus.Text.Contains(failure),
            "A launch error must keep the original hub open and explain how the restart failed");
        Check(!retry.RestartForUpdate() && retry.IsVisible && attempts == 2,
            "A missing update must leave the hub usable for another attempt");
        Check(retry.RestartForUpdate() && !retry.IsVisible && attempts == 3,
            "A successful retry must close the original hub");
        Console.WriteLine("OK    UI: update notice, single launch, busy hub, failed restart and retry.");
    }

    static void Ui()
    {
        System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        // Use WPF's base Application. BowCursor.App registers the real
        // daily check in OnStartup and must never be bootstrapped by tests.
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        AppLanguage.Set(LanguageChoice.Windows);
        TaskbarRecoveryTests();
        FolderRefusalUi();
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
                var testWindows = Path.Combine(folder, "TestWindows");
                foreach (var name in new[] { "Desktop", "Documents", "Downloads", "Music", "Pictures", "Videos", "Taskbar" })
                    Directory.CreateDirectory(Path.Combine(testWindows, name));
                foreach (var name in new[] { "File Explorer", "Google Chrome", "Visual Studio Code" })
                    using (var pin = new ShellShortcut(Path.Combine(testWindows, "Taskbar", name + ".lnk")))
                    {
                        pin.TargetPath = Path.Combine(Environment.SystemDirectory, "notepad.exe");
                        pin.Save();
                    }
                var pet = new CompanionStartup(test, store, (_, __) => { });
                string pref = Path.Combine(folder, "view.txt");
                string selection = Path.Combine(folder, "theme-selection.txt");
                int cleanCount = 0;
                void ClearTestData()
                {
                    cleanCount++;
                    Cleanup.Clear(folder, () => Cleanup.Restore(pet, manager, new IconManager(test, folder)));
                }
                MainWindow Create(Action cleanup = null)
                {
                    return ShowForTest(new MainWindow(manager, new IconManager(test, folder), pet, pref, cleanup ?? ClearTestData));
                }
                var w = Create();
                void Render(string name) => RenderFrame(w, name);
                void Category(int index)
                {
                    var links = (Panel)((Grid)w.Packs.Children[0]).Children[2];
                    Check(links.Children.Count == 3, "All three sections available in the collection");
                    Press((Button)links.Children[index]);
                }
                Check(w.Hub.IsVisible && !w.RestoreButton.IsEnabled && w.Logo.Source == Brand.Logo, "Initial catalog");
                PreviewSwitchingTests(folder, test, manager, pet);
                TaskbarSettingsUi(w, pet, test, original);
                RenderCatalog(w, "KittyApp");
                w.Width = 1480; w.Height = 894;
                Render("WideCatalog");
                w.Width = 755; w.Height = 565;
                Render("CompactCatalog");
                Check(((Grid)w.Packs.Children[0]).ActualHeight <= w.PackScroll.ViewportHeight &&
                    w.PackScroll.TranslatePoint(new Point(), w.Hub).Y <= 80,
                    "The first collection fits directly below the catalog toolbar");
                Category(2);
                Render("CompactTheme");
                Check(w.PartsPanel.IsVisible, "Open theme from catalog");
                Press(w.CatalogButton);
                Category(1);
                Check(w.Gallery.Children.Count == IconArt.Roles.Length + 1, "Open icons from catalog");
                Press(w.CatalogButton);
                w.Width = 1000; w.Height = 728;
                Category(0);
                Check(w.Gallery.Children.Count == 18 && w.Swatches.Children.Count == 6 && w.ApplyButton.IsEnabled, "Open cursors from catalog");
                Press(w.HomeTab);
                Press(w.IconTab);
                Render("Icons");
                Press((Button)((Grid)w.Packs.Children[0]).Children[0]);
                Check(w.Gallery.Children.Count == IconArt.Roles.Length + 1, "Icon gallery");
                Render("IconGallery");
                Press((Button)w.Gallery.Children[0]);
                Check(w.DialogTitle.Text == IconArt.Label(IconArt.Roles[0]), "Icon zoom");
                Press(w.DialogClose);
                Press(w.ApplyButton); WaitForWork(w);
                Check(w.ConfirmPanel.IsVisible && w.Locations.Children.Count > 0 && w.StartTiles.IsVisible &&
                    w.BarTiles.IsVisible && w.StartTiles.IsChecked == false && w.BarTiles.IsChecked == false &&
                    !w.CompanionNote.IsVisible && w.FolderDefaultCheck.IsVisible && w.FolderDefaultCheck.IsChecked == false,
                    "Native icons by default, no extra layers, elevation or startup");
                Press(w.AllTargets);
                Check(w.FolderDefaultCheck.IsChecked == false, "Select all shortcuts cannot opt into machine-wide changes");
                foreach (CheckBox item in w.Locations.Children) item.IsChecked = false;
                w.FolderDefaultCheck.IsChecked = true;
                Press(w.ConfirmApply); WaitForWork(w);
                Check(w.RestoreButton.IsEnabled && MachineFolders.Current(test) != null &&
                    !new IconManager(test, folder).CanRestore, "Apply only the system folder default using a test hive");
                Press(w.ApplyButton); WaitForWork(w);
                Check(w.FolderDefaultCheck.IsChecked == true, "Read the actual folder setting on reopen");
                foreach (CheckBox item in w.Locations.Children) item.IsChecked = false;
                w.FolderDefaultCheck.IsChecked = false;
                Press(w.ConfirmApply); WaitForWork(w);
                Check(!w.RestoreButton.IsEnabled && MachineFolders.Current(test) == null, "Revert just the generic folder icon");
                Press(w.ApplyButton); WaitForWork(w);
                Press(w.AllTargets);
                ((CheckBox)w.Locations.Children[0]).IsChecked = false;
                Press(w.ConfirmApply); WaitForWork(w);
                Check(pet.Options == Decorations.None && pet.Active == null, "Icon-only install without companion");
                Check(w.RestoreButton.IsEnabled && original.SequenceEqual(RegistrySnapshot.Capture(test).Encode()), "Icons changed pointers");
                Press(w.RestoreButton); WaitForWork(w);
                Check(!w.RestoreButton.IsEnabled && pet.Active == null, "Icon restore");
                Press(w.ThemeTab);
                RenderCatalog(w, "Themes");
                Press((Button)((Grid)w.Packs.Children[0]).Children[0]);
                Check(w.Parts.Children.Count == 8, "Missing theme choices");
                Press((Button)w.Parts.Children[4]);
                Press((Button)w.Parts.Children[7]);
                Render("Customize");
                for (int i = 0; i < 4; i++) Press((Button)w.Parts.Children[i]);
                Press(w.ApplyButton); WaitForWork(w);
                Check(w.TargetBox.IsVisible && w.CompanionNote.IsVisible && w.BarTiles.IsVisible &&
                    !w.StartTiles.IsVisible && w.BarTiles.IsChecked == false && !w.FolderDefaultCheck.IsVisible,
                    "Taskbar without app shortcuts or generic folder changes");
                Check(w.Locations.Children.Count == 3 && w.Locations.Children.OfType<CheckBox>().All(
                    c => ((string)c.Tag).StartsWith("Панель задач · ")), "Only actual taskbar pins offered");
                foreach (CheckBox item in w.Locations.Children) item.IsChecked = false;
                Press(w.ConfirmApply); WaitForWork(w);
                Check(!manager.ReadState().CanRestore && !new IconManager(test, folder).CanRestore &&
                    pet.Options == (Decorations.Taskbar | Decorations.Explorer), "Lace does not imply icons over the taskbar");
                for (int i = 0; i < 4; i++) Press((Button)w.Parts.Children[i]);
                Press((Button)w.Swatches.Children[4]);
                Press(w.ApplyButton); WaitForWork(w);
                var pins = w.Locations.Children.OfType<CheckBox>().Where(c => ((string)c.Tag).StartsWith("Панель задач · ")).ToList();
                Check(pins.Count == 3 && pins.All(c => c.IsChecked == false), "Remember pins excluded in lace-only mode");
                foreach (var pin in pins) pin.IsChecked = true;
                var excluded = w.Locations.Children.OfType<CheckBox>().First(c => ((string)c.Tag).Contains("Корзина"));
                excluded.IsChecked = false;
                string skipped = (string)excluded.Tag;
                Press(w.ConfirmApply); WaitForWork(w);
                Check((pet.Options & Decorations.Icons) == 0, "Applying a combined theme keeps optional icon layers off");
                Check(manager.ReadState().Active == Palette.All[4] && new IconManager(test, folder).Active == Palette.All[4], "Combined theme");
                Check(File.ReadAllLines(pref)[0] == Palette.All[4].Key && File.Exists(selection) &&
                    !File.ReadAllText(selection).Contains(skipped), "Save selection before closing without shortcut names");
                void ReopenTheme()
                {
                    w.Close();
                    w = Create();
                    Press(w.ThemeTab);
                    Press((Button)((Grid)w.Packs.Children[0]).Children[0]);
                }
                ReopenTheme();
                Check(w.GalleryCount.Text == "6 из 8" && w.PaletteName.Text == Palette.All[4].Name &&
                    manager.ReadState().SavedForLogin && w.RestoreButton.IsEnabled, "Reopen combined theme");
                Press(w.SettingsButton);
                Press(w.EnglishLanguage);
                Press(w.DialogClose);
                Press(w.ApplyButton); WaitForWork(w);
                var previous = w.Locations.Children.OfType<CheckBox>().Single(c => (string)c.Tag == skipped);
                Check(previous.IsChecked == false && ((TextBlock)previous.Content).Text.Contains("Recycle Bin"),
                    "Remember excluded items on reopen and language switch");
                Press(w.DialogClose);
                Press(w.SettingsButton);
                Press(w.SystemLanguage);
                Press(w.DialogClose);
                Press((Button)w.Parts.Children[5]);
                Press((Button)w.Parts.Children[6]);
                Press(w.ApplyButton); WaitForWork(w);
                Press(w.ConfirmApply); WaitForWork(w);
                ReopenTheme();
                Check(w.GalleryCount.Text == "8 из 8", "All eight options must survive a restart");
                Press(w.ApplyButton); WaitForWork(w);
                Check(w.StartTiles.IsChecked == false && w.BarTiles.IsChecked == false, "Keep native icons when all parts are on");
                Render("Surfaces");
                w.StartTiles.IsChecked = w.BarTiles.IsChecked = true;
                Press(w.ConfirmApply); WaitForWork(w);
                ReopenTheme();
                Press(w.ApplyButton); WaitForWork(w);
                Check((pet.Options & Decorations.Icons) == Decorations.Icons &&
                    w.StartTiles.IsChecked == true && w.BarTiles.IsChecked == true, "New overlay opt-ins survive restart");
                Press(w.DialogClose);
                File.WriteAllText(selection, File.ReadAllText(selection).Replace("overlays=48", "shell=112"));
                ReopenTheme();
                Press(w.ApplyButton); WaitForWork(w);
                Check(w.StartTiles.IsChecked == true && w.BarTiles.IsChecked == false, "Discard 0.5.2 taskbar and Home plates");
                Press(w.DialogClose);
                // Fall back to the real scheme and journal on upgrades from 0.5.
                var currentSelection = File.ReadAllBytes(selection);
                File.Delete(selection);
                ReopenTheme();
                Check(w.GalleryCount.Text == "8 из 8", "Legacy profile recovers cursor, desktop, folders, shortcuts and decorations");
                File.WriteAllBytes(selection, currentSelection);
                ReopenTheme();
                Press(w.RestoreButton); WaitForWork(w);
                Check(!w.RestoreButton.IsEnabled && pet.Active == null && original.SequenceEqual(RegistrySnapshot.Capture(test).Encode()), "Theme restore");
                Check(Directory.GetDirectories(testWindows).All(dir => !File.GetAttributes(dir).HasFlag(FileAttributes.ReadOnly)),
                    "Theme restore clears only the attributes set by KittyApp on test folders");
                Check(!File.Exists(selection) && w.GalleryCount.Text == "4 из 8", "Clear applied choices on restore");
                Press(w.CursorTab);
                Press((Button)((Grid)w.Packs.Children[0]).Children[0]);
                Press((Button)w.Swatches.Children[0]);
                Press(w.CatalogButton);
                Check(w.Packs.Children.Count == Catalog.Collections.Length && w.PackCount.Text == Catalog.Collections.Length.ToString() &&
                    w.Hub.IsVisible && !w.ColorPicker.IsVisible, "One card per collection in the cursor catalog");
                Check(((Button)((Grid)w.Packs.Children[0]).Children[0]).Tag == Catalog.Collections[0], "Collection card");
                w.Search.Text = "Нет совпадения";
                Check(w.Packs.Children.Count == 0 && w.EmptyHub.IsVisible, "Empty results");
                w.Search.Text = "сирень";
                Check(w.Packs.Children.Count == 1, "Search by color returns its collection");
                Render("Search");
                Press((Button)((Grid)w.Packs.Children[0]).Children[0]);
                Check(w.PaletteName.Text == "Сирень", "Color search preselects the matching palette");
                Press(w.CatalogButton);
                Press((Button)((Grid)w.Packs.Children[0]).Children[1]);
                Press(w.ClearSearch);
                Press(w.OnlySaved);
                Check(w.Packs.Children.Count == 1, "Favorite filter");
                Category(0);
                ProcessUi();
                Check(w.Gallery.IsVisible && w.ColorPicker.IsVisible && w.Swatches.Children.Count == 6, "Open color picker");
                foreach (Button swatch in w.Swatches.Children)
                {
                    Press(swatch);
                    Check(w.PaletteName.Text == ((Palette)swatch.Tag).Name, "Switch variant");
                }
                Check(original.SequenceEqual(RegistrySnapshot.Capture(test).Encode()), "Preview should not apply the theme");
                Press(w.CatalogButton);
                Press(w.OnlySaved);
                Category(0);
                Check(w.PaletteName.Text == "Сирень", "Keep last color on return");
                Press((Button)w.Swatches.Children[0]);
                Press(w.LightMode);
                Render("Gallery");
                w.Width = 755; w.Height = 565;
                Render("Compact");
                w.Width = 1000; w.Height = 728;
                Press(w.HelpButton);
                Render("Help");
                Press(w.DialogClose);
                Press(w.UpdatesButton);
                Check(w.VersionText.Text == "KittyApp " + Releases.Display(UpdateStore.Current) &&
                    w.CheckNow.IsVisible, "The release hub has the real update panel and public version");
                Render("Updates");
                Press(w.DialogClose);
                var notice = new UpdateNotice(UpdateStore.Current);
                PrepareTestWindow(notice);
                notice.Show(); ProcessUi();
                Png((Border)notice.Content, "artifacts/Notice.png", 394, 132);
                notice.Close();
                foreach (bool remove in new[] { false, true })
                {
                    var installer = new InstallationDialog(remove, true);
                    PrepareTestWindow(installer);
                    installer.Show(); ProcessUi();
                    Check(installer.Icon == Brand.Logo, "Installer branding");
                    var client = (Border)installer.Content;
                    Png(client, remove ? "artifacts/Remove.png" : "artifacts/Install.png",
                        (int)client.ActualWidth, (int)client.ActualHeight);
                    installer.Close();
                }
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
                Check(w.RestoreButton.IsEnabled, "Restore is available from the reopened catalog");
                Press(w.OnlySaved);
                Check(w.Packs.Children.Count == 1, "Saved favorites");
                Category(0);
                Check(!w.ApplyButton.IsEnabled && w.PaletteName.Text == "Сирень", "Keep installed color");
                Render("Applied");
                Press(w.RestoreButton);
                WaitForWork(w);
                Check(!w.RestoreButton.IsEnabled && original.SequenceEqual(RegistrySnapshot.Capture(test).Encode()), "Restore from UI");
                w.Close();
                string favorites = Path.Combine(folder, "favorites.txt");
                File.WriteAllLines(favorites, new[] { "kitty-v1-berry", "kitty-v1-lilac", "koi-v1", "orbit-v1",
                    "honey-v1", "frost-v1", "mixtape-v1", "panda-v1" });
                w = Create();
                Press(w.OnlySaved);
                Check(w.Packs.Children.Count == 1, "Legacy favorites merge");
                Press((Button)((Grid)w.Packs.Children[0]).Children[1]);
                Check(w.Packs.Children.Count == 0 && File.ReadAllText(favorites) == "", "Remove merged favorite");
                Press(w.OnlySaved);
                Press(w.SettingsButton);
                Press(w.RefreshButton);
                for (int i = 0; i < 500 && !w.Frame.IsEnabled; i++) { ProcessUi(); System.Threading.Thread.Sleep(10); }
                Check(w.Frame.IsEnabled && w.InfoPanel.IsVisible && w.DialogTitle.Text.StartsWith("Windows") &&
                    original.SequenceEqual(RegistrySnapshot.Capture(test).Encode()), "Refresh icons without changing the saved scheme");
                Press(w.DialogClose);
                Press(w.SettingsButton);
                Press(w.CleanupButton);
                Check(w.CleanupPanel.IsVisible && cleanCount == 0, "Require confirmation for cleanup");
                Render("Cleanup");
                Press(w.CancelCleanup);
                Check(File.Exists(pref) && cleanCount == 0, "Cancel without changes");
                Press(w.PaletteButton);
                Press((Button)w.Studio.Themes.Children[3]);
                w.SetPicture(File.ReadAllBytes("artifacts/CompactCatalog.png"));
                Press(w.Studio.Done);
                Check(w.Wallpaper.IsVisible && File.Exists(Path.Combine(folder, AppearanceOptions.FileName)),
                    "Custom appearance before cleanup");
                Press(w.SettingsButton);
                Press(w.EnglishLanguage);
                Press(w.CleanupButton);
                Press(w.ConfirmCleanup); WaitForWork(w);
                Check(!File.Exists(Path.Combine(folder, AppLanguage.FileName)) && AppLanguage.Choice == LanguageChoice.Windows &&
                    (string)w.SettingsButton.Content == "Настройки", "Cleanup returns the UI to the Windows language");
                Check(cleanCount == 1 && w.Hub.IsVisible && w.PackCount.Text == Catalog.Collections.Length.ToString(), "Reset the open UI");
                Category(0);
                Check(w.PaletteName.Text == Palette.All[0].Name, "Reset the preview palette");
                w.Close();
                Check(!File.Exists(pref) && !File.Exists(selection) && !File.Exists(favorites), "No settings recreated on close");
                Check(!File.Exists(Path.Combine(folder, AppearanceOptions.FileName)) &&
                    !File.Exists(Path.Combine(folder, AppearanceOptions.PictureName)), "Remove owned wallpaper and preferences");
                w = Create();
                Press(w.OnlySaved);
                Check(w.EmptyHub.IsVisible, "No favorites after reset");
                Render("Empty");
                CollectionUi(w, test, folder, manager, pet);
                ClearTestData();
                w.Close();
                UpdateUi(Create, folder);
                LanguageUi(Create, folder);
                using (var profile = test.CreateSubKey("Appearance"))
                    AppearanceUi(profile, Path.Combine(folder, "Appearance"));
                Console.WriteLine("OK    UI: theme selections, individual exclusions, cleanup, cancel, close after reset.");
                Console.WriteLine("OK    UI: help, preview, color, size, background, apply, close and reopen, restore.");
            }
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(path, false);
            // A failed assertion before Restore can leave the simulated known
            // folders read-only. Don't let test teardown hide the real error.
            string simulated = Path.Combine(folder, "TestWindows");
            if (Directory.Exists(simulated))
                foreach (var dir in Directory.GetDirectories(simulated))
                    File.SetAttributes(dir, File.GetAttributes(dir) & ~FileAttributes.ReadOnly);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            app.Shutdown();
        }
    }
}
