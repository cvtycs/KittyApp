#if KITTY_PREVIEW
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace BowCursor
{
    // A separate entry point keeps the installer, updater and shell helpers out
    // of the preview startup path, including when launched with command-line args.
    internal static class Preview
    {
        [STAThread]
        static int Main()
        {
            string profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KittyAppPreview");
            string key = @"Software\KittyAppPreview-" + Guid.NewGuid().ToString("N");
            using (var hive = Registry.CurrentUser.CreateSubKey(key, RegistryKeyPermissionCheck.Default, RegistryOptions.Volatile))
            {
                try
                {
                    var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
                    AppLanguage.Load(profile);
                    var store = new UpdateStore(Path.Combine(profile, "App"));
                    var window = new MainWindow(new SchemeManager(hive, profile, () => { }),
                        new IconManager(hive, profile), new CompanionStartup(hive, store, (_, __) => { }),
                        Path.Combine(profile, "view.txt"));
                    window.ConfigurePreview();
                    return app.Run(window);
                }
                finally { Registry.CurrentUser.DeleteSubKeyTree(key, false); }
            }
        }
    }

    public partial class MainWindow
    {
        internal void ConfigurePreview()
        {
            var label = new TextBlock { FontSize = 12, FontWeight = FontWeights.SemiBold };
            label.SetResourceReference(TextBlock.TextProperty, "Text.Preview");
            label.SetResourceReference(TextBlock.ForegroundProperty, "Accent");
            var badge = new Border
            {
                Padding = new Thickness(7, 2, 7, 2), Margin = new Thickness(9, 2, 0, 0),
                VerticalAlignment = VerticalAlignment.Center, CornerRadius = new CornerRadius(6),
                Child = label
            };
            badge.SetResourceReference(ToolTipProperty, "Text.PreviewDisabled");
            badge.SetResourceReference(Border.BackgroundProperty, "AccentWash");
            BrandBar.Children.Add(badge);
            ProfilePath.Text = @"%LOCALAPPDATA%\KittyAppPreview";
            StatusCaption.SetResourceReference(TextBlock.TextProperty, "Text.PreviewProfile");
            ApplyButton.ToolTipOpening += (_, __) => ApplyButton.ToolTip = Strings.PreviewDisabled;

            // Keep navigation and the icon/decoration review screen available.
            RestoreButton.Click -= RestoreClick;
            DisableTrim.Click -= StopDecorations;
            RepairTaskbar.Click -= RepairTaskbarClick;
            RemoveTaskbar.Click -= RemoveTaskbarClick;
            StartupSettings.Click -= OpenWindowsStartup;
            TaskbarActions.IsEnabled = false;
            ApplyButton.Click -= ApplyClick;
            ApplyButton.Click += async (_, __) =>
            {
                if (!WithIcons) { Notify(Strings.PreviewDisabled); return; }
                await ConfirmIcons();
                if (ConfirmPanel.IsVisible) ConfirmSummary.Text = Strings.PreviewDisabled + "\n" + ConfirmSummary.Text;
            };
            ConfirmApply.Click -= ApplyConfirmed;
            foreach (var button in new[] { ConfirmApply, RefreshButton, CleanupButton })
            {
                button.IsEnabled = false;
                button.SetResourceReference(ToolTipProperty, "Text.PreviewDisabled");
                ToolTipService.SetShowOnDisabled(button, true);
            }

            UpdatesButton.Click -= OpenUpdates;
            UpdatesButton.Click += (_, __) => ShowPanel(UpdatesPanel, Strings.Updates);
            VersionText.SetResourceReference(TextBlock.TextProperty, "Text.PreviewBuild");
            CheckStatus.SetResourceReference(TextBlock.TextProperty, "Text.PreviewUpdates");
            AutoCheck.Visibility = ScheduleHint.Visibility = RestartHint.Visibility = CheckNow.Visibility = Visibility.Collapsed;
            AutoCheck.IsChecked = false;
            AutoCheck.IsEnabled = CheckNow.IsEnabled = false;
        }
    }
}
#endif
