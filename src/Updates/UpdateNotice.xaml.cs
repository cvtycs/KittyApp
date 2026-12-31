using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;

namespace BowCursor
{
    public partial class UpdateNotice : Window
    {
        readonly Version version;
        public UpdateNotice(Version version)
        {
            InitializeComponent();
            this.version = version;
            Heading.Text = "BowCursor " + version;
            Badge.Source = Role.All[0].Draw(Palette.All[0]);
            var area = SystemParameters.WorkArea;
            Left = area.Right - Width - 18;
            Top = area.Bottom - Height - 18;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
            timer.Tick += (_, __) => { if (!IsMouseOver) Close(); };
            Loaded += (_, __) => timer.Start();
            Closed += (_, __) => timer.Stop();
        }

        void CloseNotice(object sender, RoutedEventArgs e) => Close();
        void ReadNotes(object sender, RoutedEventArgs e) { OpenRelease(version); Close(); }
        internal static void OpenRelease(Version release)
        {
            string path = release == null ? "/releases/latest" : "/releases/tag/v" + release.ToString(3);
            try { Process.Start(new ProcessStartInfo(Releases.Repo + path) { UseShellExecute = true }); }
            catch (System.ComponentModel.Win32Exception) { MessageBox.Show(Releases.Repo + path, "BowCursor"); }
        }
    }
}
