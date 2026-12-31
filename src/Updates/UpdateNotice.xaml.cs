using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;

namespace BowCursor
{
    public partial class UpdateNotice : Window
    {
        readonly Version version;
        readonly Func<bool> restart;
        public UpdateNotice(Version version, Func<bool> restart = null)
        {
            InitializeComponent();
            this.version = version;
            this.restart = restart;
            if (restart != null) OpenButton.Content = "Перезапустить";
            Heading.Text = "KittyApp " + Releases.Display(version);
            Badge.Source = IconArt.Preview("hub", Palette.All[0], 48);
            var area = SystemParameters.WorkArea;
            Left = area.Right - Width - 18;
            Top = area.Bottom - Height - 18;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
            timer.Tick += (_, __) => { if (!IsMouseOver) Close(); };
            Loaded += (_, __) => timer.Start();
            Closed += (_, __) => timer.Stop();
        }

        void CloseNotice(object sender, RoutedEventArgs e) => Close();
        void OpenApp(object sender, RoutedEventArgs e)
        {
            if (!OpenButton.IsEnabled) return;
            OpenButton.IsEnabled = false;
            try
            {
                if (restart != null)
                {
                    if (!restart()) Status.Text = "Повторите запуск чуть позже";
                    return;
                }
                // Standalone notification from the daily scheduled check.
                if (!UpdateStore.User().StartNewer(false))
                    throw new InvalidOperationException("Проверьте обновления в KittyApp ещё раз.");
                Close();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "KittyApp"); }
            finally { if (IsLoaded) OpenButton.IsEnabled = true; }
        }
        void ReadNotes(object sender, RoutedEventArgs e) { OpenRelease(version); Close(); }
        internal static void OpenRelease(Version release)
        {
            string path = release == null ? "/releases/latest" : "/releases/tag/v" + Releases.Display(release);
            try { Process.Start(new ProcessStartInfo(Releases.Repo + path) { UseShellExecute = true }); }
            catch (System.ComponentModel.Win32Exception) { MessageBox.Show(Releases.Repo + path, "KittyApp"); }
        }
    }
}
