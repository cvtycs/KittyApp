using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;

namespace BowCursor
{
    internal enum LanguageChoice { Windows, Russian, English }

    internal static class AppLanguage
    {
        internal const string FileName = "language.txt";
        static ResourceDictionary resources;
        static volatile bool english;
        internal static bool English => english;
        internal static LanguageChoice Choice { get; private set; }

        internal static string Pick(string ru, string en) => English ? en : ru;

        internal static bool UseEnglish(LanguageChoice choice, CultureInfo windows) =>
            choice == LanguageChoice.English ||
            (choice == LanguageChoice.Windows && windows.TwoLetterISOLanguageName != "ru");

        internal static void Set(LanguageChoice choice)
        {
            Choice = choice;
            // Keep the user's number/date formats and the Windows UI culture intact.
            english = UseEnglish(choice, CultureInfo.CurrentUICulture);
            if (Application.Current == null) return;
            var merged = Application.Current.Resources.MergedDictionaries;
            var next = Strings.Markup();
            int index = resources == null ? -1 : merged.IndexOf(resources);
            if (index < 0) merged.Add(next);
            else merged[index] = next;
            resources = next;
        }

        internal static LanguageChoice Read(string folder)
        {
            if (folder == null) return LanguageChoice.Windows;
            try
            {
                var file = new FileInfo(Path.Combine(folder, FileName));
                if (file.Exists && file.Length <= 16)
                {
                    switch (File.ReadAllText(file.FullName).Trim())
                    {
                        case "ru": return LanguageChoice.Russian;
                        case "en": return LanguageChoice.English;
                    }
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            return LanguageChoice.Windows;
        }

        internal static void Load(string folder) => Set(Read(folder));

        internal static void Save(string folder, LanguageChoice choice)
        {
            if (folder != null)
            {
                string path = Path.Combine(folder, FileName);
                if (choice == LanguageChoice.Windows)
                {
                    if (Directory.Exists(folder)) File.Delete(path);
                }
                else
                {
                    Directory.CreateDirectory(folder);
                    LocalFiles.AtomicWrite(path, Encoding.UTF8.GetBytes(choice == LanguageChoice.English ? "en" : "ru"), true);
                }
            }
            Set(choice);
        }
    }

    public partial class MainWindow
    {
        void SelectLanguage()
        {
            SelectOption((int)AppLanguage.Choice, SystemLanguage, RussianLanguage, EnglishLanguage);
        }

        void ChangeLanguage(object sender, RoutedEventArgs e)
        {
            var choice = sender == EnglishLanguage ? LanguageChoice.English :
                sender == RussianLanguage ? LanguageChoice.Russian : LanguageChoice.Windows;
            if (AppLanguage.Choice == choice) return;
            try { AppLanguage.Save(AppearanceFolder, choice); }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Info(Strings.SaveSettingsFailed, error.Message);
                return;
            }
            SelectLanguage();
            DialogTitle.Text = Strings.Settings;
            foreach (System.Windows.Controls.Button button in Sizes.Children)
                System.Windows.Automation.AutomationProperties.SetName(button, button.Tag + Strings.Pixels);
            RefreshLanguage();
            ShowScreen(inHub, true);
        }

        void RefreshLanguage()
        {
            // Generated content isn't bound to the XAML resource dictionary.
            BuildSwatches();
            SyncSwatches();
            FitNavigation(false);
            updateMessage = repairOffer == null ? null : Strings.RepairOffer;
            if (ScheduleStatus.Text.Length > 0) ScheduleStatus.Text = store?.Enabled == true ?
                Strings.SchedulerUnavailable : Strings.TaskRemovalFailed;
            desktop = GetDesktop();
        }
    }
}
