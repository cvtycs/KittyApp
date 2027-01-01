using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using BowCursor;

static partial class Checks
{
    static void LanguageUi(Func<Action, MainWindow> create, string folder)
    {
        var thread = Thread.CurrentThread;
        var original = thread.CurrentUICulture;
        var path = Path.Combine(folder, AppLanguage.FileName);
        Check(!File.Exists(path) && AppLanguage.Read(folder) == LanguageChoice.Windows, "No language override on first launch");
        var windows = LanguageChoice.Windows;
        Check(!AppLanguage.UseEnglish(windows, new CultureInfo("ru-RU")) &&
            AppLanguage.UseEnglish(windows, new CultureInfo("en-GB")) &&
            AppLanguage.UseEnglish(windows, new CultureInfo("fr-FR")), "Windows UI language and English fallback");
        File.WriteAllText(path, "unexpected");
        AppLanguage.Load(folder);
        Check(AppLanguage.Choice == windows && !AppLanguage.English, "Invalid language falls back to Windows");
        var w = create(null);
        void Shot(string name) => RenderFrame(w, "English-" + name);
        void OpenPack(Button tab)
        {
            Press(tab);
            Press((Button)((Grid)w.Packs.Children[0]).Children[0]);
        }
        try
        {
            Press(w.SettingsButton);
            Check(Selector.GetIsSelected(w.SystemLanguage) && w.DialogTitle.Text == "Настройки", "Automatic language in settings");
            w.ShowHotspot.IsChecked = true;
            Press(w.EnglishLanguage);
            ProcessUi();
            Check(w.ShowHotspot.IsChecked == true && (string)w.SettingsButton.Content == "Settings" &&
                w.DialogTitle.Text == "Settings" && (string)w.SystemLanguage.Content == "Windows default" &&
                w.SettingsVersion.Text == "KittyApp " + Releases.Display(UpdateStore.Current) &&
                Selector.GetIsSelected(w.EnglishLanguage), "Immediate language switch preserves pending options");
            Shot("settings");
            Press(w.SettingsTaskbar);
            Check(w.TaskbarPanel.IsVisible && w.DialogTitle.Text == "Taskbar" && w.TaskbarStatus.Text == "Decorations are off" &&
                w.TaskbarIconHint.Text.Contains("Taskbar · Other apps") &&
                (string)w.RepairTaskbar.Content == "Turn on and start at sign-in", "English taskbar recovery");
            Shot("taskbar");
            Press(w.TaskbarBack);
            Check(w.ShowHotspot.IsChecked == true && w.SettingsPanel.IsVisible, "Recovery preserves pending options");
            Press(w.CleanupButton);
            Shot("cleanup");
            Press(w.CancelCleanup);
            Check(AppLanguage.Read(folder) == LanguageChoice.English, "English override written immediately");
            w.Close();
            AppLanguage.Load(folder);
            w = create(null);
            Check(w.HubTitle.Text == "Collections" && w.Title == "KittyApp — Catalog" &&
                (string)w.CollapseMenu.Content == "Collapse menu", "English interface survives reopening on Russian Windows");
            RenderCatalog(w, "English-catalog");
            foreach (string word in new[] { "Клубника", "Strawberry", "berry" })
                Check(Catalog.Search(word, _ => true).Single().Single() == Palette.All[0], "Find the same color in either language");
            Press(w.PaletteButton);
            Check((string)w.Studio.StyleTab.Content == "Style" &&
                (string)((Button)w.Studio.Themes.Children[0]).ToolTip == "Graphite", "Localize shared palettes");
            Shot("appearance");
            Press(w.Studio.BackgroundTab);
            Shot("background");
            Press(w.Studio.EffectsTab);
            Shot("effects");
            Press(w.Studio.Done);
            OpenPack(w.CursorTab);
            Press((Button)w.Swatches.Children[5]);
            Check(w.PaletteName.Text == "Lilac" && w.ApplyLabel.Text == "Apply cursors", "English cursor pack");
            Shot("colors");
            Press((Button)w.Gallery.Children[0]);
            Check(w.DialogTitle.Text == "Normal select" && w.DetailCount.Text == "1 of 17", "English cursor details");
            Press(w.DialogClose);
            OpenPack(w.IconTab);
            Check(IconArt.Label("pc") == "This PC", "English icon gallery");
            Shot("icons");
            Check(IconManager.DisplayLabel(@"Частые папки · C:\Мои файлы") == @"Frequent folders · C:\Мои файлы",
                "Do not translate user paths");
            OpenPack(w.ThemeTab);
            Press((Button)w.Parts.Children[4]);
            Press((Button)w.Parts.Children[7]);
            Check(w.GalleryCount.Text == "6 of 8", "English theme selection");
            Shot("customize");
            Press(w.ApplyButton); WaitForWork(w);
            var targets = w.Locations.Children.OfType<CheckBox>().ToList();
            Check(targets.Any(c => (string)c.Tag == "Папки · Документы" && ((TextBlock)c.Content).Text == "Folders · Documents"),
                "Localize target captions without changing exclusion IDs");
            Shot("surfaces");
            Press(w.DialogClose);
            Press(w.SettingsButton);
            Press(w.RussianLanguage);
            ProcessUi();
            Check(w.GalleryCount.Text == "6 из 8" && w.PaletteName.Text == "Сирень" &&
                w.DialogTitle.Text == "Настройки" && w.Studio.Themes.Children.Count == 8,
                "Preserve uncommitted theme choices and color on language switch");
            w.Close();
            thread.CurrentUICulture = new CultureInfo("en-US");
            AppLanguage.Load(folder);
            w = create(null);
            Check(!AppLanguage.English && (string)w.HomeTab.Content == "Каталог", "Explicit Russian overrides English Windows");
            Press(w.SettingsButton);
            Press(w.SystemLanguage);
            ProcessUi();
            Check(!File.Exists(path) && w.DialogTitle.Text == "Settings", "Returning to the Windows setting deletes the override");
            Press(w.DialogClose);
            Press(w.UpdatesButton);
            Check(w.DialogTitle.Text == "Updates" && (string)w.CheckNow.Content == "Check now", "English updates panel");
            var popup = new UpdateNotice(UpdateStore.Current, () => false);
            PrepareTestWindow(popup);
            popup.Show();
            ProcessUi();
            Check((string)popup.OpenButton.Content == "Restart" && popup.Status.Text == "Your update is ready", "English update notice");
            popup.Close();
            Check(new InstallationDialog(false, true).Title == "Install KittyApp" &&
                new InstallationDialog(true, false).Title == "Uninstall KittyApp", "English installer and uninstaller");
        }
        finally
        {
            w.Close();
            thread.CurrentUICulture = original;
            AppLanguage.Set(windows);
        }
        Console.WriteLine("OK    UI: Windows language detection, bilingual search, live switching, saved override and reset.");
    }
}
