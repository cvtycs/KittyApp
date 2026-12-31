using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace BowCursor
{
    internal sealed class InstallationDialog : Window
    {
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            // Older Windows builds leave the native caption unchanged.
            const int DwmUseImmersiveDarkMode = 20;
            int enabled = 1;
            DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, DwmUseImmersiveDarkMode, ref enabled, sizeof(int));
        }

        public InstallationDialog(bool remove, bool daily)
        {
            Title = remove ? Strings.UninstallTitle : Strings.InstallTitle;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.Height;
            Width = 480;
            UseLayoutRounding = true;
            FontFamily = new FontFamily("Segoe UI");
            Resources = Brand.Styles();
            Foreground = (Brush)Resources["Ink"];
            Background = (Brush)Resources["CanvasBrush"];
            var panel = new StackPanel();
            Content = new Border { Background = Background, Padding = new Thickness(28, 18, 28, 26), Child = panel };
            Icon = Brand.Logo;
            var brand = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(-8, 0, 0, 0) };
            var mascot = new Image { Width = 62, Height = 62, Source = Brand.Logo };
            RenderOptions.SetBitmapScalingMode(mascot, BitmapScalingMode.HighQuality);
            brand.Children.Add(mascot);
            brand.Children.Add(Brand.Wordmark(Resources, 26));
            brand.Children.Add(new TextBlock
            {
                Text = Releases.Display(UpdateStore.Current), Foreground = (Brush)Resources["Muted"],
                FontSize = 14, Margin = new Thickness(10, 4, 0, 0), VerticalAlignment = VerticalAlignment.Center
            });
            panel.Children.Add(brand);
            void Line(string text, string style = "Paragraph") =>
                panel.Children.Add(new TextBlock
                {
                    Text = text, Style = (Style)Resources[style], TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 10, 0, 0)
                });
            if (remove)
            {
                Line(Strings.ConfirmUninstall, "Subtitle");
                Line(Strings.UninstallSummary);
                Line(Strings.KeepDownloads);
            }
            else
            {
                Line(Strings.ConfirmInstall, "Subtitle");
                Line(Strings.InstallSummary);
                var location = new DockPanel();
                location.Children.Add(new TextBlock
                {
                    Text = Strings.InstallFolder, Foreground = (Brush)Resources["Muted"], FontSize = 13
                });
                location.Children.Add(new TextBlock
                {
                    Text = @"%LOCALAPPDATA%\" + System.IO.Path.GetFileName(SchemeManager.UserFolder) + @"\App",
                    FontSize = 13, TextAlignment = TextAlignment.Right, TextWrapping = TextWrapping.Wrap
                });
                panel.Children.Add(new Border
                {
                    Background = (Brush)Resources["Surface"], CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(14, 10, 14, 10), Margin = new Thickness(0, 14, 0, 4),
                    Child = location
                });
                Line(daily ? Strings.InstallDaily
                    : Strings.UpdatesRemainOff);
            }
            var actions = new Grid { Margin = new Thickness(0, 22, 0, 0) };
            actions.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            actions.ColumnDefinitions.Add(new ColumnDefinition());
            var cancel = new Button { Style = (Style)Resources["Secondary"], Content = Strings.Cancel, IsCancel = true };
            var ok = new Button
            {
                Style = (Style)Resources["Action"], Content = remove ? Strings.Uninstall : Strings.InstallOpen,
                Margin = new Thickness(12, 0, 0, 0)
            };
            ok.Click += (_, __) => DialogResult = true;
            Grid.SetColumn(ok, 1);
            actions.Children.Add(cancel);
            actions.Children.Add(ok);
            panel.Children.Add(actions);
        }
    }
}
