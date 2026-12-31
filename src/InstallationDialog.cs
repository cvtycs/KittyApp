using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BowCursor
{
    internal sealed class InstallationDialog : Window
    {
        public InstallationDialog(bool remove, bool daily)
        {
            Title = remove ? "Удаление KittyApp" : "Установка KittyApp";
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.Height;
            Width = 480;
            UseLayoutRounding = true;
            FontFamily = new FontFamily("Segoe UI");
            Resources = new ResourceDictionary
            {
                Source = new Uri("/" + typeof(InstallationDialog).Assembly.GetName().Name + ";component/Controls.xaml", UriKind.Relative)
            };
            Foreground = (Brush)Resources["Ink"];
            Background = Ink.Color("#FFF9FB");
            var panel = new StackPanel { Margin = new Thickness(28, 22, 28, 26) };
            Content = panel;
            var logo = IconArt.Preview("hub", Palette.All[0], 64);
            Icon = logo;
            var brand = new StackPanel { Orientation = Orientation.Horizontal };
            brand.Children.Add(new Image { Width = 50, Height = 50, Source = logo });
            brand.Children.Add(new TextBlock
            {
                Text = "KittyApp", Style = (Style)Resources["Title"], Margin = new Thickness(12, 0, 0, 0)
            });
            brand.Children.Add(new TextBlock
            {
                Text = Releases.Display(UpdateStore.Current), Foreground = (Brush)Resources["Muted"],
                FontSize = 14, Margin = new Thickness(10, 4, 0, 0), VerticalAlignment = VerticalAlignment.Center
            });
            panel.Children.Add(brand);
            void Line(string text, string style = "Paragraph") =>
                panel.Children.Add(new TextBlock { Text = text, Style = (Style)Resources[style] });
            if (remove)
            {
                Line("Удалить приложение и вернуть оформление?", "Subtitle");
                Line("KittyApp восстановит курсоры и значки из резервных копий, затем удалит локальные версии, ярлыки, настройки и задание обновления.");
                Line("Скачанный файл и экспортированные архивы останутся у вас.");
            }
            else
            {
                Line("Установить для вашей учётной записи?", "Subtitle");
                Line("Ярлыки появятся на рабочем столе и в меню «Пуск». Приложение сохранится в папке\n%LOCALAPPDATA%\\" + System.IO.Path.GetFileName(SchemeManager.UserFolder) + "\\App.");
                Line(daily ? "Каждый день в 13:00 KittyApp будет проверять GitHub и загружать новые версии через Планировщик Windows. Проверку можно отключить в разделе «Обновления»."
                    : "Автоматические обновления останутся выключенными.");
                Line("Курсоры и значки изменятся только по вашему выбору.");
            }
            var actions = new Grid { Margin = new Thickness(0, 22, 0, 0) };
            actions.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            actions.ColumnDefinitions.Add(new ColumnDefinition());
            var cancel = new Button { Style = (Style)Resources["Secondary"], Content = "Отмена", IsCancel = true };
            var ok = new Button
            {
                Style = (Style)Resources["Action"], Content = remove ? "Удалить KittyApp" : "Установить и открыть",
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
